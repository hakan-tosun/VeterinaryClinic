using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Services;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminAppointmentsController : Controller
    {
        private readonly AppointmentService _appointmentService;

        public AdminAppointmentsController(
            AppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var appointments = await _appointmentService
                .GetAllAppointmentsAsync();

            return View(appointments);
        }
    }
}