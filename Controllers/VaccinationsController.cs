using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Models;
using VeterinaryClinic.Services;
using VeterinaryClinic.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VaccinationsController : Controller
    {
        private readonly VaccinationService _vaccinationService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VaccinationsController(
            VaccinationService vaccinationService,
            UserManager<ApplicationUser> userManager)
        {
            _vaccinationService = vaccinationService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int petId)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _vaccinationService
                .GetPetForVeterinarianAsync(petId, userId);

            if (pet == null)
            {
                return NotFound();
            }

            return View(pet);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int petId)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _vaccinationService
                .GetPetForVeterinarianAsync(petId, userId);

            if (pet == null)
            {
                return NotFound();
            }

            ViewBag.Pet = pet;

            ViewBag.FirstExaminationDate = await _vaccinationService
                .GetFirstExaminationDateAsync(pet.Id, userId);

            var model = new VaccinationCreateViewModel
            {
                PetId = pet.Id,
                VaccinationDate = DateOnly.FromDateTime(DateTime.Today)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccinationCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var pet = await _vaccinationService
                .GetPetForVeterinarianAsync(model.PetId, userId);

            if (pet == null)
            {
                return NotFound();
            }

            ViewBag.Pet = pet;

            ViewBag.FirstExaminationDate = await _vaccinationService
                .GetFirstExaminationDateAsync(pet.Id, userId);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var error = await _vaccinationService
                    .CreateVaccinationAsync(userId, model);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                    return View(model);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Aşı kaydı oluşturulamadı. Lütfen tekrar deneyiniz.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Aşı kaydı başarıyla oluşturuldu.";

            return RedirectToAction(nameof(Index),
                new { petId = model.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var vaccination = await _vaccinationService
                .GetVaccinationAsync(id, userId);

            if (vaccination == null)
            {
                return NotFound();
            }

            ViewBag.Pet = vaccination.Pet;

            ViewBag.FirstExaminationDate = await _vaccinationService
                .GetFirstExaminationDateAsync(
                    vaccination.PetId, userId);

            var model = new VaccinationEditViewModel
            {
                Id = vaccination.Id,
                PetId = vaccination.PetId,
                VaccineName = vaccination.VaccineName,
                VaccinationDate = vaccination.VaccinationDate,
                NextDoseDate = vaccination.NextDoseDate,
                Notes = vaccination.Notes
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
        [FromRoute] int id, VaccinationEditViewModel model)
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

            var vaccination = await _vaccinationService
                .GetVaccinationAsync(id, userId);

            if (vaccination == null)
            {
                return NotFound();
            }

            if (vaccination.PetId != model.PetId)
            {
                return BadRequest();
            }

            ViewBag.Pet = vaccination.Pet;

            ViewBag.FirstExaminationDate = await _vaccinationService
                .GetFirstExaminationDateAsync(
                    vaccination.PetId, userId);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var error = await _vaccinationService
                    .UpdateVaccinationAsync(userId, model);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                    return View(model);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Aşı kaydı güncellenemedi. Lütfen tekrar deneyiniz.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Aşı kaydı başarıyla güncellendi.";

            return RedirectToAction(nameof(Index),
                new { petId = vaccination.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var vaccination = await _vaccinationService
                .GetVaccinationAsync(id, userId);

            if (vaccination == null)
            {
                return NotFound();
            }

            return View(vaccination);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
        [FromRoute] int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var vaccination = await _vaccinationService
                .GetVaccinationAsync(id, userId);

            if (vaccination == null)
            {
                return NotFound();
            }

            var petId = vaccination.PetId;

            try
            {
                var error = await _vaccinationService
                    .DeleteVaccinationAsync(id, userId);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                    return View("Delete", vaccination);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Aşı kaydı silinemedi. Lütfen tekrar deneyiniz.");

                return View("Delete", vaccination);
            }

            TempData["SuccessMessage"] =
                "Aşı kaydı başarıyla silindi.";

            return RedirectToAction(nameof(Index),
                new { petId = petId });
        }

    }
}