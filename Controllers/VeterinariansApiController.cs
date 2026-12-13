
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.DTOs;
using VeterinaryClinic.Services;

namespace VeterinaryClinic.Controllers
{
    [ApiController]
    [Route("api/veterinarians")]
    [Authorize(Roles = "Member")]
    public class VeterinariansApiController : ControllerBase
    {
        private readonly AppointmentService _appointmentService;

        public VeterinariansApiController(
            AppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpGet]
        public async Task<ActionResult<List<VeterinarianDto>>> GetByService(
            [FromQuery] int serviceId)
        {
            if (serviceId <= 0)
            {
                return BadRequest(new
                {
                    message = "Geçerli bir hizmet seçilmelidir."
                });
            }

            var serviceExists = await _appointmentService
                .ServiceExistsAsync(serviceId);

            if (!serviceExists)
            {
                return NotFound(new
                {
                    message = "Seçilen hizmet bulunamadı."
                });
            }

            var veterinarians = await _appointmentService
                .GetAvailableVeterinariansAsync(serviceId);

            var result = veterinarians.Select(v => new VeterinarianDto
            {
                Id = v.Id,
                Name = $"{v.FirstName} {v.LastName}"
            }).ToList();

            return Ok(result);
        }
    }
}
