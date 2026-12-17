using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Services;
using VeterinaryClinic.Models;
using VeterinaryClinic.ViewModels;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AppointmentService _appointments;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinariansController(
            AppointmentService appointments, ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _appointments = appointments;
            _userManager = userManager;
        }

        // Veterinerleri listeleme
        public async Task<IActionResult> Index()
        {
            var veterinarians = await _context.Veterinarians
                .Include(v => v.User)
                .OrderBy(v => v.FirstName)
                .ThenBy(v => v.LastName)
                .ToListAsync();

            return View(veterinarians);
        }

        // Veteriner atama formunu açma
        [HttpGet]
        public async Task<IActionResult> Create(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Index", "Users");
            }

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return NotFound();
            }

            if (!await _userManager.IsInRoleAsync(user, "Member") ||
                await _userManager.IsInRoleAsync(user, "Admin") ||
                await _userManager.IsInRoleAsync(user, "Veterinarian") ||
                await _context.Veterinarians.AnyAsync(v => v.UserId == userId))
            {
                return BadRequest();
            }

            ViewBag.FullName = $"{user.FirstName} {user.LastName}";
            ViewBag.Email = user.Email;

            return View(new VeterinarianCreateViewModel
            {
                UserId = user.Id
            });
        }

        // Kullanıcıyı veteriner olarak atama
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VeterinarianCreateViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.UserId))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(model.UserId);

            if (user == null)
            {
                return NotFound();
            }

            if (!await _userManager.IsInRoleAsync(user, "Member") ||
                await _userManager.IsInRoleAsync(user, "Admin") ||
                await _userManager.IsInRoleAsync(user, "Veterinarian") ||
                await _context.Veterinarians.AnyAsync(v => v.UserId == user.Id))
            {
                return BadRequest();
            }

            ViewBag.FullName = $"{user.FirstName} {user.LastName}";
            ViewBag.Email = user.Email;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var clinic = await _context.Clinics.FirstOrDefaultAsync();

            if (clinic == null)
            {
                ModelState.AddModelError("", "Klinik kaydı bulunamadı.");
                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Veteriner rolünün atanması
            var addResult = await _userManager.AddToRoleAsync(
                user, "Veterinarian");

            if (!addResult.Succeeded)
            {
                foreach (var error in addResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View(model);
            }

            // Üye rolünün kaldırılması
            var removeResult = await _userManager.RemoveFromRoleAsync(
                user, "Member");

            if (!removeResult.Succeeded)
            {
                foreach (var error in removeResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View(model);
            }

            // Veteriner profilinin oluşturulması
            var veterinarian = new Veterinarian
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = model.PhoneNumber,
                Biography = model.Biography,
                IsActive = model.IsActive,
                ClinicId = clinic.Id,
                UserId = user.Id
            };

            _context.Veterinarians.Add(veterinarian);

            await _context.SaveChangesAsync();

            // Eski oturum bilgilerinin geçersiz kılınması
            var stampResult =
                await _userManager.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                foreach (var error in stampResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View(model);
            }

            await transaction.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var veterinarian = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.VeterinarianSpecialties)
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
            {
                return NotFound();
            }

            ViewBag.FullName =
                $"{veterinarian.FirstName} {veterinarian.LastName}";

            ViewBag.Email = veterinarian.User.Email;

            var model = new VeterinarianEditViewModel
            {
                Id = veterinarian.Id,
                PhoneNumber = veterinarian.PhoneNumber,
                Biography = veterinarian.Biography,
                IsActive = veterinarian.IsActive,

                AllSpecialties = await _context.Specialties
                    .OrderBy(s => s.Name)
                    .ToListAsync(),

                SelectedSpecialtyIds = veterinarian.VeterinarianSpecialties
                    .Select(vs => vs.SpecialtyId)
                    .ToList(),

                AllServices = await _context.Services
                    .OrderBy(s => s.Name)
                    .ToListAsync(),

                SelectedServiceIds = veterinarian.VeterinarianServices
                    .Select(vs => vs.ServiceId)
                    .ToList()
            };

            var clinicHours = await _context.ClinicWorkingHours
                .Where(h => h.ClinicId == veterinarian.ClinicId)
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
                .ToListAsync();

            foreach (var hour in clinicHours)
            {
                var availability = veterinarian.Availabilities
                    .FirstOrDefault(a => a.DayOfWeek == hour.DayOfWeek);

                model.Availabilities.Add(new VeterinarianAvailabilityViewModel
                {
                    DayOfWeek = hour.DayOfWeek,

                    StartTime = availability?.StartTime ?? hour.OpeningTime,
                    EndTime = availability?.EndTime ?? hour.ClosingTime,

                    IsAvailable = availability != null && !hour.IsClosed,

                    ClinicOpeningTime = hour.OpeningTime,
                    ClinicClosingTime = hour.ClosingTime,
                    IsClinicClosed = hour.IsClosed
                });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, VeterinarianEditViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var veterinarian = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.VeterinarianSpecialties)
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
            {
                return NotFound();
            }

            ViewBag.FullName =
                $"{veterinarian.FirstName} {veterinarian.LastName}";

            ViewBag.Email = veterinarian.User.Email;

            model.AllSpecialties = await _context.Specialties
                .OrderBy(s => s.Name)
                .ToListAsync();

            model.AllServices = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            var selectedSpecialtyIds = model.SelectedSpecialtyIds
                .Distinct()
                .ToList();

            var selectedServiceIds = model.SelectedServiceIds
                .Distinct()
                .ToList();

            // Uzmanlık seçimlerinin doğrulanması
            var validSpecialtyIds = model.AllSpecialties
                .Select(s => s.Id)
                .ToList();

            if (selectedSpecialtyIds.Any(id => !validSpecialtyIds.Contains(id)))
            {
                ModelState.AddModelError("",
                    "Geçersiz uzmanlık alanı seçildi.");
            }

            // Hizmet seçimlerinin doğrulanması
            var validServiceIds = model.AllServices
                .Select(s => s.Id)
                .ToList();

            if (selectedServiceIds.Any(id => !validServiceIds.Contains(id)))
            {
                ModelState.AddModelError("",
                    "Geçersiz hizmet seçildi.");
            }

            var clinicHours = await _context.ClinicWorkingHours
                .Where(h => h.ClinicId == veterinarian.ClinicId)
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
                .ToListAsync();

            foreach (var hour in clinicHours)
            {
                var availability = veterinarian.Availabilities
                    .FirstOrDefault(a => a.DayOfWeek == hour.DayOfWeek);

                model.Availabilities.Add(new VeterinarianAvailabilityViewModel
                {
                    DayOfWeek = hour.DayOfWeek,

                    StartTime = availability?.StartTime ?? hour.OpeningTime,
                    EndTime = availability?.EndTime ?? hour.ClosingTime,

                    IsAvailable = availability != null && !hour.IsClosed,

                    ClinicOpeningTime = hour.OpeningTime,
                    ClinicClosingTime = hour.ClosingTime,
                    IsClinicClosed = hour.IsClosed
                });
            }

            if (ModelState.IsValid)
            {
                var removedIds = veterinarian.VeterinarianServices
                    .Select(vs => vs.ServiceId).Except(selectedServiceIds).ToArray();
                var error = await _appointments.CheckVeterinarianChangeAsync(
                    id, veterinarian.IsActive && !model.IsActive, removedIds);
                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Genel bilgilerin güncellenmesi
            veterinarian.PhoneNumber = model.PhoneNumber;
            veterinarian.Biography = model.Biography;
            veterinarian.IsActive = model.IsActive;

            // Uzmanlık bağlantılarının güncellenmesi
            var existingSpecialtyIds = veterinarian.VeterinarianSpecialties
                .Select(vs => vs.SpecialtyId)
                .ToList();

            var removedSpecialties = veterinarian.VeterinarianSpecialties
                .Where(vs => !selectedSpecialtyIds.Contains(vs.SpecialtyId))
                .ToList();

            _context.VeterinarianSpecialties.RemoveRange(removedSpecialties);

            foreach (var specialtyId in selectedSpecialtyIds)
            {
                if (!existingSpecialtyIds.Contains(specialtyId))
                {
                    _context.VeterinarianSpecialties.Add(
                        new VeterinarianSpecialty
                        {
                            VeterinarianId = veterinarian.Id,
                            SpecialtyId = specialtyId
                        });
                }
            }

            // Hizmet bağlantılarının güncellenmesi
            var existingServiceIds = veterinarian.VeterinarianServices
                .Select(vs => vs.ServiceId)
                .ToList();

            var removedServices = veterinarian.VeterinarianServices
                .Where(vs => !selectedServiceIds.Contains(vs.ServiceId))
                .ToList();

            _context.VeterinarianServices.RemoveRange(removedServices);

            foreach (var serviceId in selectedServiceIds)
            {
                if (!existingServiceIds.Contains(serviceId))
                {
                    _context.VeterinarianServices.Add(
                        new VeterinarianService
                        {
                            VeterinarianId = veterinarian.Id,
                            ServiceId = serviceId
                        });
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var veterinarian = await _context.Veterinarians
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
            {
                return NotFound();
            }

            return View(veterinarian);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veterinarian = await _context.Veterinarians
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
            {
                return NotFound();
            }

            // İlişkili randevuların kontrol edilmesi
            bool hasAppointments = await _context.Appointments
                .AnyAsync(a => a.VeterinarianId == id);

            if (hasAppointments)
            {
                ModelState.AddModelError("",
                    "Randevu kaydı bulunan veteriner silinemez.");

                return View("Delete", veterinarian);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var user = veterinarian.User;

            // Veteriner rolünün kaldırılması
            var removeResult = await _userManager.RemoveFromRoleAsync(
                user, "Veterinarian");

            if (!removeResult.Succeeded)
            {
                foreach (var error in removeResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View("Delete", veterinarian);
            }

            // Üye rolünün tekrar atanması
            var addResult = await _userManager.AddToRoleAsync(
                user, "Member");

            if (!addResult.Succeeded)
            {
                foreach (var error in addResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View("Delete", veterinarian);
            }

            // Oturum bilgilerinin geçersiz kılınması
            var stampResult =
                await _userManager.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                foreach (var error in stampResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                await transaction.RollbackAsync();
                return View("Delete", veterinarian);
            }

            // Veteriner profilinin silinmesi
            try
            {
                _context.Veterinarians.Remove(veterinarian);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError("",
                    "Veteriner kaydı ilişkili kayıtlar nedeniyle silinemedi.");

                return View("Delete", veterinarian);
            }

            return RedirectToAction(nameof(Index));
        }


    }
}