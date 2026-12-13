using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.DTOs;
using VeterinaryClinic.Services;

namespace VeterinaryClinic.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = "Admin")]
    public class ReportsApiController : ControllerBase
    {
        private readonly AppointmentService _appointmentService;

        public ReportsApiController(
            AppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpGet("services")]
        public async Task<ActionResult<List<ServiceReportDto>>> GetServiceReport()
        {
            var report = await _appointmentService
                .GetServiceReportAsync();

            return Ok(report);
        }
    }
}