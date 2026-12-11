using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Models;
using VeterinaryClinic.Services;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinaryClinic.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Member")]
    public class AppointmentsController : Controller
    {
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AppointmentsController(
            AppointmentService appointmentService,
            UserManager<ApplicationUser> userManager)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var appointments = await _appointmentService
                .GetUserAppointmentsAsync(userId);

            return View(appointments);
        }

        private async Task PopulateListsAsync(AppointmentCreateViewModel model, string userId)
        {
            var pets = await _appointmentService.GetUserPetsAsync(userId);

            model.Pets = pets.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name
            }).ToList();

            var services = await _appointmentService.GetServicesAsync();

            model.Services = services.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} - {s.DurationInMinutes} dk. - {s.Price:N2} ₺"
            }).ToList();

            if (model.ServiceId.HasValue)
            {
                var veterinarians = await _appointmentService
                    .GetAvailableVeterinariansAsync(model.ServiceId.Value);

                model.Veterinarians = veterinarians.Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"{v.FirstName} {v.LastName}"
                }).ToList();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var model = new AppointmentCreateViewModel();

            await PopulateListsAsync(model, userId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            if (!ModelState.IsValid)
            {
                await PopulateListsAsync(model, userId);
                return View(model);
            }

            var appointmentDate = model.Date!.Value
                .ToDateTime(model.Time!.Value);

            try
            {
                var error = await _appointmentService.CreateAppointmentAsync(
                    userId,
                    model.PetId!.Value,
                    model.ServiceId!.Value,
                    model.VeterinarianId!.Value,
                    appointmentDate);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);

                    await PopulateListsAsync(model, userId);
                    return View(model);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu kaydedilemedi. Lütfen tekrar deneyiniz.");

                await PopulateListsAsync(model, userId);
                return View(model);
            }
            catch (SqlException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu işlemi tamamlanamadı. Lütfen tekrar deneyiniz.");

                await PopulateListsAsync(model, userId);
                return View(model);
            }

            TempData["SuccessMessage"] =
                "Randevunuz başarıyla oluşturuldu. Veteriner onayı bekleniyor.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetVeterinarians(int serviceId)
        {
            if (serviceId <= 0)
            {
                return BadRequest();
            }

            var veterinarians = await _appointmentService
                .GetAvailableVeterinariansAsync(serviceId);

            var result = veterinarians.Select(v => new
            {
                id = v.Id,
                name = $"{v.FirstName} {v.LastName}"
            });

            return Json(result);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var appointment = await _appointmentService
                .GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Pending ||
                appointment.AppointmentDate < DateTime.Now.AddHours(1))
            {
                return BadRequest("Bu randevu düzenlenemez.");
            }

            var model = new AppointmentEditViewModel
            {
                Id = appointment.Id,
                PetId = appointment.PetId,
                ServiceId = appointment.ServiceId,
                VeterinarianId = appointment.VeterinarianId,
                Date = DateOnly.FromDateTime(appointment.AppointmentDate),
                Time = TimeOnly.FromDateTime(appointment.AppointmentDate)
            };

            await PopulateListsAsync(model, userId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, AppointmentEditViewModel model)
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

            var appointment = await _appointmentService
                .GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Pending ||
                appointment.AppointmentDate < DateTime.Now.AddHours(1))
            {
                return BadRequest("Bu randevu düzenlenemez.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateListsAsync(model, userId);
                return View(model);
            }

            var appointmentDate = model.Date!.Value
                .ToDateTime(model.Time!.Value);

            try
            {
                var error = await _appointmentService.UpdateAppointmentAsync(
                    id,
                    userId,
                    model.PetId!.Value,
                    model.ServiceId!.Value,
                    model.VeterinarianId!.Value,
                    appointmentDate);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);

                    await PopulateListsAsync(model, userId);
                    return View(model);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu güncellenemedi. Lütfen tekrar deneyiniz.");

                await PopulateListsAsync(model, userId);
                return View(model);
            }
            catch (SqlException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu işlemi tamamlanamadı. Lütfen tekrar deneyiniz.");

                await PopulateListsAsync(model, userId);
                return View(model);
            }

            TempData["SuccessMessage"] =
                "Randevunuz başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var appointment = await _appointmentService
                .GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Approved)
            {
                return BadRequest("Bu randevu iptal edilemez.");
            }

            if (appointment.AppointmentDate < DateTime.Now.AddHours(1))
            {
                return BadRequest(
                    "Randevular en geç başlangıç saatinden 1 saat önce iptal edilebilir.");
            }

            return View(appointment);
        }

        [HttpPost]
        [ActionName("Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed([FromRoute] int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var appointment = await _appointmentService
                .GetUserAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            try
            {
                var error = await _appointmentService
                    .CancelAppointmentAsync(id, userId);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                    return View("Cancel", appointment);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu iptal edilemedi. Lütfen tekrar deneyiniz.");

                return View("Cancel", appointment);
            }
            catch (SqlException)
            {
                ModelState.AddModelError(string.Empty,
                    "Randevu işlemi tamamlanamadı. Lütfen tekrar deneyiniz.");

                return View("Cancel", appointment);
            }

            TempData["SuccessMessage"] =
                "Randevunuz başarıyla iptal edildi.";

            return RedirectToAction(nameof(Index));
        }
    }
}