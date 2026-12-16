using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;
using System.Data;
using VeterinaryClinic.DTOs;

namespace VeterinaryClinic.Services
{
    public class AppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Appointment>> GetUserAppointmentsAsync(string userId)
        {
            return await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .Where(a => a.Pet.OwnerId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<List<Pet>> GetUserPetsAsync(string userId)
        {
            return await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<(Pet? Pet, string? Error)> FindUserPetAsync(string userId, string name)
        {
            var pets = await GetUserPetsAsync(userId);
            var matches = pets.Where(p => string.Equals(
                p.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
            return matches.Count switch
            {
                0 => (null, "Size ait bu isimde bir evcil hayvan bulunamadı."),
                1 => (matches[0], null),
                _ => (null, "Aynı isimde birden fazla evcil hayvanınız bulunmaktadır.")
            };
        }

        public async Task<List<Service>> GetServicesAsync()
        {
            return await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<List<Veterinarian>> GetAvailableVeterinariansAsync(int serviceId)
        {
            return await _context.Veterinarians
                .Where(v => v.IsActive &&
                    v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
                .OrderBy(v => v.FirstName)
                .ThenBy(v => v.LastName)
                .ToListAsync();
        }

        public async Task<string?> ValidateAppointmentAsync(
            string userId,
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime appointmentDate,
            int? excludedAppointmentId = null)
        {
            // Evcil hayvan sahipliği kontrolü
            var petExists = await _context.Pets
                .AnyAsync(p => p.Id == petId && p.OwnerId == userId);

            if (!petExists)
            {
                return "Geçersiz evcil hayvan seçimi.";
            }

            // Hizmet kontrolü
            var service = await _context.Services.FindAsync(serviceId);

            if (service == null)
            {
                return "Seçilen hizmet bulunamadı.";
            }

            return await ValidateScheduleAsync(petId, serviceId, veterinarianId,
                appointmentDate, service.DurationInMinutes, excludedAppointmentId);
        }

        private async Task<string?> ValidateScheduleAsync(
            int petId, int serviceId, int veterinarianId, DateTime appointmentDate,
            int duration, int? excludedAppointmentId)
        {
            // Veteriner kontrolü
            var veterinarian = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);

            if (veterinarian == null || !veterinarian.IsActive)
            {
                return "Seçilen veteriner aktif değil veya bulunamadı.";
            }

            if (!veterinarian.VeterinarianServices
                .Any(vs => vs.ServiceId == serviceId))
            {
                return "Seçilen veteriner bu hizmeti sunmamaktadır.";
            }

            // Geçmiş tarih ve saat kontrolü
            if (appointmentDate.Ticks % TimeSpan.TicksPerMinute != 0)
            {
                return "Randevu saatini saat ve dakika olarak giriniz.";
            }

            if (appointmentDate <= DateTime.Now)
            {
                return "Geçmiş bir tarih veya saate randevu alınamaz.";
            }

            // Randevunun başlangıç ve bitiş zamanı
            var appointmentEnd = appointmentDate.AddMinutes(duration);

            var day = appointmentDate.DayOfWeek;

            if (appointmentEnd.Date != appointmentDate.Date)
            {
                return "Randevu aynı gün içerisinde tamamlanmalıdır.";
            }

            var startTime = TimeOnly.FromDateTime(appointmentDate);
            var endTime = TimeOnly.FromDateTime(appointmentEnd);

            // Klinik çalışma saatleri kontrolü
            var workingHour = await _context.ClinicWorkingHours
                .FirstOrDefaultAsync(h =>
                    h.ClinicId == veterinarian.ClinicId &&
                    h.DayOfWeek == day);

            if (workingHour == null || workingHour.IsClosed)
            {
                return "Klinik seçilen gün kapalıdır.";
            }

            if (!FitsHours(workingHour, appointmentDate, duration))
            {
                return "Randevu klinik çalışma saatleri dışında kalmaktadır.";
            }

            // Veteriner müsaitliği kontrolü
            var isAvailable = veterinarian.Availabilities.Any(a =>
                a.DayOfWeek == day &&
                startTime >= a.StartTime &&
                endTime <= a.EndTime);

            if (!isAvailable)
            {
                return "Veteriner seçilen tarih ve saatte müsait değildir.";
            }

            // Randevu çakışması kontrolü
            var hasConflict = await ConflictingAppointments(
                _context.Appointments, veterinarianId, petId, appointmentDate,
                appointmentEnd, excludedAppointmentId).AnyAsync();

            if (hasConflict)
            {
                return "Seçilen saat aralığında çakışan bir randevu bulunmaktadır.";
            }

            return null;
        }

        public async Task<string?> CreateAppointmentAsync(
            string userId,
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime appointmentDate)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var error = await ValidateAppointmentAsync(
                userId,
                petId,
                serviceId,
                veterinarianId,
                appointmentDate);

            if (error != null)
            {
                return error;
            }

            var service = await _context.Services.FindAsync(serviceId);

            if (service == null)
            {
                return "Seçilen hizmet bulunamadı.";
            }

            var appointment = new Appointment
            {
                PetId = petId,
                ServiceId = serviceId,
                VeterinarianId = veterinarianId,
                AppointmentDate = appointmentDate,
                DurationInMinutes = service.DurationInMinutes,
                Price = service.Price,
                Status = AppointmentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return null;
        }

        public async Task<Appointment?> GetUserAppointmentAsync(int id, string userId)
        {
            return await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.Pet.OwnerId == userId);
        }

        public async Task<string?> UpdateAppointmentAsync(
            int id,
            string userId,
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime appointmentDate)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var appointment = await GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return "Randevu bulunamadı.";
            }

            if (appointment.Status != AppointmentStatus.Pending)
            {
                return "Yalnızca bekleyen randevular düzenlenebilir.";
            }

            if (appointment.AppointmentDate < DateTime.Now.AddHours(1))
            {
                return "Randevular en geç başlangıç saatinden 1 saat önce düzenlenebilir.";
            }

            var error = await ValidateAppointmentAsync(
                userId,
                petId,
                serviceId,
                veterinarianId,
                appointmentDate,
                id);

            if (error != null)
            {
                return error;
            }

            var service = await _context.Services.FindAsync(serviceId);

            if (service == null)
            {
                return "Seçilen hizmet bulunamadı.";
            }

            appointment.PetId = petId;
            appointment.ServiceId = serviceId;
            appointment.VeterinarianId = veterinarianId;
            appointment.AppointmentDate = appointmentDate;
            appointment.DurationInMinutes = service.DurationInMinutes;
            appointment.Price = service.Price;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return null;
        }

        public async Task<string?> CancelAppointmentAsync(int id, string userId)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var appointment = await GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return "Randevu bulunamadı.";
            }

            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Approved)
            {
                return "Bu randevu iptal edilemez.";
            }

            if (appointment.AppointmentDate < DateTime.Now.AddHours(1))
            {
                return "Randevular en geç başlangıç saatinden 1 saat önce iptal edilebilir.";
            }

            _context.Appointments.Remove(appointment);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return null;
        }

        private static IQueryable<Appointment> ActiveAppointments(
            IQueryable<Appointment> source, DateTime after)
        {
            return source.Where(a =>
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.AppointmentDate.AddMinutes(a.DurationInMinutes) > after);
        }

        private static IQueryable<Appointment> ConflictingAppointments(
            IQueryable<Appointment> source, int veterinarianId, int? petId,
            DateTime start, DateTime end, int? excludedId = null)
        {
            return ActiveAppointments(source, start).Where(a =>
                (a.VeterinarianId == veterinarianId || a.PetId == petId) &&
                a.Id != excludedId && a.AppointmentDate < end);
        }

        private static bool FitsHours(ClinicWorkingHour hours, DateTime start, int duration)
        {
            var end = start.AddMinutes(duration);
            return !hours.IsClosed && start.Date == end.Date &&
                TimeOnly.FromDateTime(start) >= hours.OpeningTime &&
                TimeOnly.FromDateTime(end) <= hours.ClosingTime;
        }

        public async Task<string?> CheckClinicHoursAsync(
            int clinicId, IEnumerable<ClinicWorkingHour> changes)
        {
            var days = changes.ToDictionary(h => h.DayOfWeek);
            if (days.Count == 0) return null;

            var appointments = await ActiveAppointments(_context.Appointments.AsNoTracking(), DateTime.Now)
                .Where(a => a.Veterinarian.ClinicId == clinicId)
                .OrderBy(a => a.AppointmentDate)
                .Select(a => new { a.AppointmentDate, a.DurationInMinutes })
                .ToListAsync();

            foreach (var a in appointments)
            {
                if (days.TryGetValue(a.AppointmentDate.DayOfWeek, out var hours) &&
                    !FitsHours(hours, a.AppointmentDate, a.DurationInMinutes))
                {
                    return $"{a.AppointmentDate:dd.MM.yyyy HH:mm} tarihli randevu yeni çalışma saatlerinin dışında kalıyor. Değişiklik kaydedilmedi.";
                }
            }
            return null;
        }

        public async Task<string?> CheckVeterinarianChangeAsync(
            int veterinarianId, bool deactivating, int[] removedServiceIds)
        {
            if (!deactivating && removedServiceIds.Length == 0) return null;

            var appointments = ActiveAppointments(_context.Appointments.AsNoTracking(), DateTime.Now).Where(a => a.VeterinarianId == veterinarianId);
            if (!deactivating)
            {
                appointments = appointments.Where(a => removedServiceIds.Contains(a.ServiceId));
            }

            var conflict = await appointments.OrderBy(a => a.AppointmentDate)
                .Select(a => (DateTime?)a.AppointmentDate).FirstOrDefaultAsync();
            if (conflict == null) return null;

            return deactivating
                ? $"{conflict:dd.MM.yyyy HH:mm} tarihli randevu nedeniyle veteriner pasif duruma getirilemez."
                : $"{conflict:dd.MM.yyyy HH:mm} tarihli randevuda kullanılan hizmet kaldırılamaz.";
        }

        public async Task<List<Appointment>> GetAllAppointmentsAsync()
        {
            return await _context.Appointments
                .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<List<Appointment>> GetVeterinarianAppointmentsAsync(string userId)
        {
            return await _context.Appointments
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .Where(a => a.Veterinarian.UserId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<string?> UpdateAppointmentStatusAsync(
            int id,
            string userId,
            AppointmentStatus newStatus)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Veterinarian.UserId == userId);

            if (appointment == null)
            {
                return "Randevu bulunamadı.";
            }

            if (appointment.Status != AppointmentStatus.Pending)
            {
                return "Yalnızca bekleyen randevular üzerinde bu işlem yapılabilir.";
            }

            if (newStatus != AppointmentStatus.Approved &&
                newStatus != AppointmentStatus.Rejected)
            {
                return "Geçersiz randevu durumu.";
            }

            if (newStatus == AppointmentStatus.Approved &&
                appointment.AppointmentDate <= DateTime.Now)
            {
                return "Geçmiş randevular onaylanamaz.";
            }

            if (newStatus == AppointmentStatus.Approved &&
                !appointment.Veterinarian.IsActive)
            {
                return "Pasif veterinerler randevu onaylayamaz.";
            }

            if (newStatus == AppointmentStatus.Approved)
            {
                var error = await ValidateScheduleAsync(
                    appointment.PetId, appointment.ServiceId, appointment.VeterinarianId,
                    appointment.AppointmentDate, appointment.DurationInMinutes, appointment.Id);
                if (error != null)
                {
                    return error;
                }
            }

            appointment.Status = newStatus;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return null;
        }

        public async Task<Appointment?> GetVeterinarianAppointmentAsync(int id, string userId)
        {
            return await _context.Appointments
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Veterinarian.UserId == userId);
        }

        public async Task<string?> CompleteAppointmentAsync(
            int id,
            string userId,
            string examinationNotes)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var appointment = await GetVeterinarianAppointmentAsync(
                id, userId);

            if (appointment == null)
            {
                return "Randevu bulunamadı.";
            }

            if (appointment.Status != AppointmentStatus.Approved)
            {
                return "Yalnızca onaylanmış randevular tamamlanabilir.";
            }

            if (appointment.AppointmentDate > DateTime.Now)
            {
                return "Randevu zamanı gelmeden muayene tamamlanamaz.";
            }

            if (string.IsNullOrWhiteSpace(examinationNotes))
            {
                return "Muayene notu zorunludur.";
            }

            if (examinationNotes.Length > 2000)
            {
                return "Muayene notu en fazla 2000 karakter olabilir.";
            }

            appointment.ExaminationNotes = examinationNotes.Trim();
            appointment.Status = AppointmentStatus.Completed;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return null;
        }

        public async Task<bool> ServiceExistsAsync(int serviceId)
        {
            return await _context.Services
                .AnyAsync(s => s.Id == serviceId);
        }

        public async Task<List<ServiceReportDto>> GetServiceReportAsync()
        {
            return await _context.Services
                .Select(s => new ServiceReportDto
                {
                    ServiceId = s.Id,

                    ServiceName = s.Name,

                    TotalAppointments = s.Appointments.Count(),

                    CompletedAppointments = s.Appointments.Count(a =>
                        a.Status == AppointmentStatus.Completed),

                    Revenue = s.Appointments
                        .Where(a => a.Status == AppointmentStatus.Completed)
                        .Sum(a => (decimal?)a.Price) ?? 0m
                })
                .OrderBy(s => s.ServiceName)
                .ToListAsync();
        }

        public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(
            int serviceId, DateOnly date, int? petId = null)
        {
            var result = new List<AvailableSlotDto>();

            var service = await _context.Services.FindAsync(serviceId);

            if (service == null ||
                date < DateOnly.FromDateTime(DateTime.Today))
            {
                return result;
            }

            var veterinarians = await GetAvailableVeterinariansAsync(serviceId);

            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            var now = DateTime.Now;

            foreach (var veterinarian in veterinarians)
            {
                // Klinik çalışma saatlerini getir
                var clinicHour = await _context.ClinicWorkingHours
                    .FirstOrDefaultAsync(h =>
                        h.ClinicId == veterinarian.ClinicId &&
                        h.DayOfWeek == date.DayOfWeek);

                if (clinicHour == null || clinicHour.IsClosed)
                {
                    continue;
                }

                // Veterinerin seçilen gündeki müsaitliğini getir
                var availability = await _context.VeterinarianAvailabilities
                    .FirstOrDefaultAsync(a =>
                        a.VeterinarianId == veterinarian.Id &&
                        a.DayOfWeek == date.DayOfWeek);

                if (availability == null)
                {
                    continue;
                }

                // Klinik ve veteriner çalışma saatlerinin kesişimini bul
                var startTime = availability.StartTime > clinicHour.OpeningTime
                    ? availability.StartTime
                    : clinicHour.OpeningTime;

                var endTime = availability.EndTime < clinicHour.ClosingTime
                    ? availability.EndTime
                    : clinicHour.ClosingTime;

                var start = date.ToDateTime(startTime);
                var end = date.ToDateTime(endTime);

                var appointments = await ConflictingAppointments(
                        _context.Appointments, veterinarian.Id, petId, dayStart, dayEnd)
                    .Select(a => new { a.AppointmentDate, a.DurationInMinutes })
                    .ToListAsync();

                // 15 dakikalık aralıklarla uygun saatleri kontrol et
                for (var slot = start;
                     slot.AddMinutes(service.DurationInMinutes) <= end;
                     slot = slot.AddMinutes(15))
                {
                    if (slot <= now)
                    {
                        continue;
                    }

                    var slotEnd = slot.AddMinutes(
                        service.DurationInMinutes);

                    var hasConflict = appointments.Any(a =>
                        a.AppointmentDate < slotEnd &&
                        a.AppointmentDate.AddMinutes(a.DurationInMinutes) > slot);

                    if (hasConflict)
                    {
                        continue;
                    }

                    result.Add(new AvailableSlotDto
                    {
                        VeterinarianId = veterinarian.Id,
                        VeterinarianName =
                            $"{veterinarian.FirstName} {veterinarian.LastName}",
                        StartTime = slot,
                        EndTime = slotEnd
                    });
                }
            }

            return result
                .OrderBy(s => s.StartTime)
                .ThenBy(s => s.VeterinarianName)
                .ToList();
        }

    }
}