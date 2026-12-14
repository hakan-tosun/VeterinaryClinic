using System.Security.Claims;
using System.Text.Json;
using VeterinaryClinic.DTOs;

namespace VeterinaryClinic.Services
{
    public class PendingAppointmentService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PendingAppointmentService(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private string GetSessionKey()
        {
            var userId = _httpContextAccessor.HttpContext?
                .User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException(
                    "Kullanıcı oturumu bulunamadı.");
            }

            return $"PendingAppointment_{userId}";
        }

        public void Save(PendingAppointmentDto appointment)
        {
            appointment.CreatedAt = DateTime.UtcNow;

            var json = JsonSerializer.Serialize(appointment);

            _httpContextAccessor.HttpContext!.Session
                .SetString(GetSessionKey(), json);
        }

        public PendingAppointmentDto? Get()
        {
            var json = _httpContextAccessor.HttpContext!
                .Session.GetString(GetSessionKey());

            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            var appointment =
                JsonSerializer.Deserialize<PendingAppointmentDto>(
                    json);

            if (appointment == null)
            {
                return null;
            }

            // Onay bekleyen randevu 5 dakika geçerlidir.
            if (DateTime.UtcNow - appointment.CreatedAt >
                TimeSpan.FromMinutes(5))
            {
                Clear();
                return null;
            }

            return appointment;
        }

        public void Clear()
        {
            _httpContextAccessor.HttpContext!.Session
                .Remove(GetSessionKey());
        }
    }
}