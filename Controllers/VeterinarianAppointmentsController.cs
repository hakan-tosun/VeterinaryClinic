using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Models;
using VeterinaryClinic.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using VeterinaryClinic.ViewModels;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VeterinarianAppointmentsController : Controller
    {
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinarianAppointmentsController(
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
                .GetVeterinarianAppointmentsAsync(userId);

            return View(appointments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            return await ChangeStatusAsync(
                id, AppointmentStatus.Approved);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            return await ChangeStatusAsync(
                id, AppointmentStatus.Rejected);
        }

        private async Task<IActionResult> ChangeStatusAsync(
            int id, AppointmentStatus status)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            try
            {
                var error = await _appointmentService
                    .UpdateAppointmentStatusAsync(id, userId, status);

                if (error != null)
                {
                    TempData["ErrorMessage"] = error;
                }
                else
                {
                    TempData["SuccessMessage"] =
                        status == AppointmentStatus.Approved
                        ? "Randevu başarıyla onaylandı."
                        : "Randevu başarıyla reddedildi.";
                }
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Randevu durumu güncellenemedi.";
            }
            catch (SqlException)
            {
                TempData["ErrorMessage"] =
                    "İşlem tamamlanamadı. Lütfen tekrar deneyiniz.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Complete(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            var appointment = await _appointmentService
                .GetVeterinarianAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Approved ||
                appointment.AppointmentDate > DateTime.Now)
            {
                return BadRequest("Bu randevu henüz tamamlanamaz.");
            }

            ViewBag.Appointment = appointment;

            var model = new ExaminationViewModel
            {
                Id = appointment.Id
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(
            [FromRoute] int id, ExaminationViewModel model)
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
                .GetVeterinarianAppointmentAsync(id, userId);

            if (appointment == null)
            {
                return NotFound();
            }

            ViewBag.Appointment = appointment;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var error = await _appointmentService
                    .CompleteAppointmentAsync(
                        id,
                        userId,
                        model.ExaminationNotes);

                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                    return View(model);
                }
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Muayene kaydedilemedi. Lütfen tekrar deneyiniz.");

                return View(model);
            }
            catch (SqlException)
            {
                ModelState.AddModelError(string.Empty,
                    "İşlem tamamlanamadı. Lütfen tekrar deneyiniz.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Muayene başarıyla tamamlandı ve notlar kaydedildi.";

            return RedirectToAction(nameof(Index));
        }

    }
}