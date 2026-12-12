using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;
using VeterinaryClinic.ViewModels;
using System.Data;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VeterinarianPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinarianPanelController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var veterinarian = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianSpecialties)
                    .ThenInclude(vs => vs.Specialty)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veterinarian == null)
            {
                return NotFound();
            }

            return View(veterinarian);
        }

        [HttpGet]
        public async Task<IActionResult> Availability()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var veterinarian = await _context.Veterinarians
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veterinarian == null)
            {
                return NotFound();
            }

            var clinicHours = await _context.ClinicWorkingHours
                .Where(h => h.ClinicId == veterinarian.ClinicId)
                .ToListAsync();

            var model = new AvailabilityEditViewModel();

            foreach (var hour in clinicHours
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7))
            {
                var availability = veterinarian.Availabilities
                    .FirstOrDefault(a => a.DayOfWeek == hour.DayOfWeek);

                model.Availabilities.Add(
                    new VeterinarianAvailabilityViewModel
                    {
                        DayOfWeek = hour.DayOfWeek,

                        IsAvailable = availability != null &&
                                      !hour.IsClosed,

                        StartTime = availability?.StartTime ??
                                    hour.OpeningTime,

                        EndTime = availability?.EndTime ??
                                  hour.ClosingTime,

                        ClinicOpeningTime = hour.OpeningTime,
                        ClinicClosingTime = hour.ClosingTime,
                        IsClinicClosed = hour.IsClosed
                    });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Availability(AvailabilityEditViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var veterinarian = await _context.Veterinarians
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veterinarian == null)
            {
                return NotFound();
            }

            var clinicHours = await _context.ClinicWorkingHours
                .Where(h => h.ClinicId == veterinarian.ClinicId)
                .ToListAsync();

            // Haftanın yedi gününün eksiksiz gönderilmesini kontrol et
            if (model.Availabilities.Count != 7 ||
                model.Availabilities.Select(a => a.DayOfWeek)
                    .Distinct().Count() != 7)
            {
                return BadRequest("Geçersiz müsaitlik bilgileri.");
            }

            // Müsaitlik saatlerini doğrula
            for (int i = 0; i < model.Availabilities.Count; i++)
            {
                var item = model.Availabilities[i];

                var clinicHour = clinicHours.FirstOrDefault(
                    h => h.DayOfWeek == item.DayOfWeek);

                if (clinicHour == null)
                {
                    return BadRequest("Geçersiz gün bilgisi.");
                }

                item.ClinicOpeningTime = clinicHour.OpeningTime;
                item.ClinicClosingTime = clinicHour.ClosingTime;
                item.IsClinicClosed = clinicHour.IsClosed;

                if (!item.IsAvailable)
                {
                    continue;
                }

                if (clinicHour.IsClosed)
                {
                    ModelState.AddModelError(
                        $"Availabilities[{i}].IsAvailable",
                        "Kliniğin kapalı olduğu gün müsaitlik belirlenemez.");
                }

                if (item.StartTime >= item.EndTime)
                {
                    ModelState.AddModelError(
                        $"Availabilities[{i}].EndTime",
                        "Bitiş saati başlangıç saatinden sonra olmalıdır.");
                }

                if (item.StartTime < clinicHour.OpeningTime ||
                    item.EndTime > clinicHour.ClosingTime)
                {
                    ModelState.AddModelError(
                        $"Availabilities[{i}].EndTime",
                        "Müsaitlik saatleri klinik çalışma saatleri içerisinde olmalıdır.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Mevcut randevuları kontrol et
            var now = DateTime.Now;

            var appointments = await _context.Appointments
                .Where(a =>
                    a.VeterinarianId == veterinarian.Id &&
                    a.AppointmentDate.AddMinutes(a.DurationInMinutes) > now &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Approved))
                .ToListAsync();

            foreach (var appointment in appointments)
            {
                var day = appointment.AppointmentDate.DayOfWeek;

                var startTime = TimeOnly.FromDateTime(
                    appointment.AppointmentDate);

                var endTime = TimeOnly.FromDateTime(
                    appointment.AppointmentDate
                        .AddMinutes(appointment.DurationInMinutes));

                var isAvailable = model.Availabilities.Any(a =>
                    a.DayOfWeek == day &&
                    a.IsAvailable &&
                    a.StartTime <= startTime &&
                    a.EndTime >= endTime);

                if (!isAvailable)
                {
                    ModelState.AddModelError(string.Empty,
                        $"{appointment.AppointmentDate:dd.MM.yyyy HH:mm} " +
                        "tarihli randevunuz yeni müsaitlik saatlerinizin dışında kalmaktadır.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Eski müsaitlik kayıtlarını kaldır
            _context.VeterinarianAvailabilities
                .RemoveRange(veterinarian.Availabilities);

            // Yeni müsaitlik kayıtlarını oluştur
            foreach (var item in model.Availabilities)
            {
                if (item.IsAvailable)
                {
                    _context.VeterinarianAvailabilities.Add(
                        new VeterinarianAvailability
                        {
                            VeterinarianId = veterinarian.Id,
                            DayOfWeek = item.DayOfWeek,
                            StartTime = item.StartTime,
                            EndTime = item.EndTime
                        });
                }
            }

            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Müsaitlik saatleri kaydedilemedi. Lütfen tekrar deneyiniz.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Müsaitlik saatleriniz başarıyla güncellendi.";

            return RedirectToAction(nameof(Availability));
        }

    }
}