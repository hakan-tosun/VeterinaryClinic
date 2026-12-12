using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;
using VeterinaryClinic.ViewModels;

namespace VeterinaryClinic.Services
{
    public class VaccinationService
    {
        private readonly ApplicationDbContext _context;

        public VaccinationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> CanManageVaccinationsAsync(
            int petId, string userId)
        {
            return await _context.Appointments.AnyAsync(a =>
                a.PetId == petId &&
                a.Veterinarian.UserId == userId &&
                a.Status == AppointmentStatus.Completed);
        }

        public async Task<Pet?> GetPetForVeterinarianAsync(
            int petId, string userId)
        {
            if (!await CanManageVaccinationsAsync(petId, userId))
            {
                return null;
            }

            return await _context.Pets
                .Include(p => p.Owner)
                .Include(p => p.Vaccinations)
                .FirstOrDefaultAsync(p => p.Id == petId);
        }

        public async Task<List<Vaccination>> GetUserVaccinationsAsync(
            int petId, string userId)
        {
            return await _context.Vaccinations
                .Where(v => v.PetId == petId &&
                            v.Pet.OwnerId == userId)
                .OrderByDescending(v => v.VaccinationDate)
                .ToListAsync();
        }

        private async Task<string?> ValidateVaccinationAsync(
        Pet pet, string userId, VaccinationCreateViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.VaccineName))
            {
                return "Aşı adı zorunludur.";
            }

            if (model.VaccineName.Length > 100)
            {
                return "Aşı adı en fazla 100 karakter olabilir.";
            }

            if (!model.VaccinationDate.HasValue)
            {
                return "Aşı tarihi zorunludur.";
            }

            if (model.VaccinationDate.Value >
                DateOnly.FromDateTime(DateTime.Today))
            {
                return "Aşı tarihi gelecekte olamaz.";
            }

            var examinationDate = await GetFirstExaminationDateAsync(
            pet.Id, userId);

            if (!examinationDate.HasValue)
            {
                return "Tamamlanmış muayene kaydı bulunamadı.";
            }

            if (model.VaccinationDate.Value < examinationDate.Value)
            {
                return "Aşı tarihi muayene tarihinden önce olamaz.";
            }

            if (model.NextDoseDate.HasValue &&
                model.NextDoseDate.Value <= model.VaccinationDate.Value)
            {
                return "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.";
            }

            if (model.Notes != null && model.Notes.Length > 500)
            {
                return "Notlar en fazla 500 karakter olabilir.";
            }

            return null;
        }

        public async Task<string?> CreateVaccinationAsync(
            string userId, VaccinationCreateViewModel model)
        {
            var pet = await GetPetForVeterinarianAsync(
                model.PetId, userId);

            if (pet == null)
            {
                return "Evcil hayvan bulunamadı veya işlem yetkiniz yok.";
            }

            var error = await ValidateVaccinationAsync(
                pet, userId, model);

            if (error != null)
            {
                return error;
            }

            var vaccination = new Vaccination
            {
                PetId = pet.Id,
                VaccineName = model.VaccineName.Trim(),
                VaccinationDate = model.VaccinationDate!.Value,
                NextDoseDate = model.NextDoseDate,
                Notes = string.IsNullOrWhiteSpace(model.Notes)
                    ? null
                    : model.Notes.Trim()
            };

            _context.Vaccinations.Add(vaccination);

            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<DateOnly?> GetFirstExaminationDateAsync(int petId, string userId)
        {
            var examinationDate = await _context.Appointments
                .Where(a =>
                    a.PetId == petId &&
                    a.Veterinarian.UserId == userId &&
                    a.Status == AppointmentStatus.Completed)
                .OrderBy(a => a.AppointmentDate)
                .Select(a => (DateTime?)a.AppointmentDate)
                .FirstOrDefaultAsync();

            return examinationDate.HasValue
                ? DateOnly.FromDateTime(examinationDate.Value)
                : null;
        }

        public async Task<Vaccination?> GetVaccinationAsync(int id, string userId)
        {
            return await _context.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v =>
                    v.Id == id &&
                    v.Pet.Appointments.Any(a =>
                        a.Veterinarian.UserId == userId &&
                        a.Status == AppointmentStatus.Completed));
        }

        public async Task<string?> UpdateVaccinationAsync(
            string userId, VaccinationEditViewModel model)
        {
            var vaccination = await GetVaccinationAsync(
                model.Id, userId);

            if (vaccination == null)
            {
                return "Aşı kaydı bulunamadı veya işlem yetkiniz yok.";
            }

            if (vaccination.PetId != model.PetId)
            {
                return "Geçersiz evcil hayvan bilgisi.";
            }

            var error = await ValidateVaccinationAsync(
                vaccination.Pet, userId, model);

            if (error != null)
            {
                return error;
            }

            vaccination.VaccineName = model.VaccineName.Trim();
            vaccination.VaccinationDate = model.VaccinationDate!.Value;
            vaccination.NextDoseDate = model.NextDoseDate;

            vaccination.Notes = string.IsNullOrWhiteSpace(model.Notes)
                ? null
                : model.Notes.Trim();

            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<string?> DeleteVaccinationAsync(int id, string userId)
        {
            var vaccination = await GetVaccinationAsync(
                id, userId);

            if (vaccination == null)
            {
                return "Aşı kaydı bulunamadı veya işlem yetkiniz yok.";
            }

            _context.Vaccinations.Remove(vaccination);

            await _context.SaveChangesAsync();

            return null;
        }

    }
}