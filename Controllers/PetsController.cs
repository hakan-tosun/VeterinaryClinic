using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;
using VeterinaryClinic.ViewModels;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Member")]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PetsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(pets);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            // Doğum tarihinin kontrol edilmesi
            if (model.BirthDate.HasValue &&
                model.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("BirthDate",
                    "Doğum tarihi bugünden sonraki bir tarih olamaz.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var pet = new Pet
            {
                Name = model.Name.Trim(),
                Species = model.Species.Trim(),
                Breed = model.Breed.Trim(),
                BirthDate = model.BirthDate!.Value,
                Weight = model.Weight!.Value,
                OwnerId = userId
            };

            _context.Pets.Add(pet);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == id &&
                                          p.OwnerId == userId);

            if (pet == null)
            {
                return NotFound();
            }

            var model = new PetEditViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                Weight = pet.Weight
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, PetEditViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == id &&
                                          p.OwnerId == userId);

            if (pet == null)
            {
                return NotFound();
            }

            // Doğum tarihinin kontrol edilmesi
            if (model.BirthDate.HasValue &&
                model.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("BirthDate",
                    "Doğum tarihi bugünden sonraki bir tarih olamaz.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Evcil hayvan bilgilerinin güncellenmesi
            pet.Name = model.Name.Trim();
            pet.Species = model.Species.Trim();
            pet.Breed = model.Breed.Trim();
            pet.BirthDate = model.BirthDate!.Value;
            pet.Weight = model.Weight!.Value;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == id &&
                                          p.OwnerId == userId);

            if (pet == null)
            {
                return NotFound();
            }

            return View(pet);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == id &&
                                          p.OwnerId == userId);

            if (pet == null)
            {
                return NotFound();
            }

            // Randevu kayıtlarının kontrol edilmesi
            bool hasAppointments = await _context.Appointments
                .AnyAsync(a => a.PetId == id);

            if (hasAppointments)
            {
                ModelState.AddModelError("",
                    "Randevu kaydı bulunan evcil hayvan silinemez.");

                return View("Delete", pet);
            }

            // Aşı kayıtlarının kontrol edilmesi
            bool hasVaccinations = await _context.Vaccinations
                .AnyAsync(v => v.PetId == id);

            if (hasVaccinations)
            {
                ModelState.AddModelError("",
                    "Aşı kaydı bulunan evcil hayvan silinemez.");

                return View("Delete", pet);
            }

            try
            {
                _context.Pets.Remove(pet);

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("",
                    "Evcil hayvan ilişkili kayıtlar nedeniyle silinemedi.");

                return View("Delete", pet);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _context.Pets
                .Include(p => p.Vaccinations)
                .Include(p => p.Appointments
                    .Where(a => a.Status == AppointmentStatus.Completed))
                    .ThenInclude(a => a.Veterinarian)
                .Include(p => p.Appointments
                    .Where(a => a.Status == AppointmentStatus.Completed))
                    .ThenInclude(a => a.Service)
                .FirstOrDefaultAsync(p =>
                    p.Id == id && p.OwnerId == userId);

            if (pet == null)
            {
                return NotFound();
            }

            return View(pet);
        }
    }
}