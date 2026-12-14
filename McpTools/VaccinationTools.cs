using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VeterinaryClinic.Services;

namespace VeterinaryClinic.McpTools
{
    [McpServerToolType]
    public class VaccinationTools
    {
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Kullanıcının evcil hayvanına ait aşı geçmişini ve sonraki doz tarihlerini listeler.")]
        public static async Task<object> GetVaccinationSchedule(
            AppointmentService appointmentService,
            VaccinationService vaccinationService,
            ClaimsPrincipal user,

            [Description("Evcil hayvanın adı.")]
            string hayvanAdi)
        {
            if (user.Identity?.IsAuthenticated != true ||
                !user.IsInRole("Member"))
            {
                return new
                {
                    success = false,
                    message = "Bu işlemi gerçekleştirme yetkiniz yok."
                };
            }

            var userId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return new
                {
                    success = false,
                    message = "Kullanıcı bilgisi bulunamadı."
                };
            }

            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return new
                {
                    success = false,
                    message = "Hayvan adı zorunludur."
                };
            }

            var pets = await appointmentService
                .GetUserPetsAsync(userId);

            var matchingPets = pets
                .Where(p => string.Equals(
                    p.Name,
                    hayvanAdi.Trim(),
                    StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            if (matchingPets.Count == 0)
            {
                return new
                {
                    success = false,
                    message = "Size ait bu isimde bir evcil hayvan bulunamadı."
                };
            }

            if (matchingPets.Count > 1)
            {
                return new
                {
                    success = false,
                    message = "Aynı isimde birden fazla evcil hayvanınız bulunmaktadır."
                };
            }

            var pet = matchingPets[0];

            var vaccinations = await vaccinationService
                .GetUserVaccinationsAsync(pet.Id, userId);

            var today = DateOnly.FromDateTime(DateTime.Today);

            var result = vaccinations.Select(v => new
            {
                vaccineName = v.VaccineName,
                vaccinationDate = v.VaccinationDate,
                nextDoseDate = v.NextDoseDate,
                notes = v.Notes,

                nextDoseStatus = !v.NextDoseDate.HasValue
                    ? "Belirtilmemiş"
                    : v.NextDoseDate.Value < today
                        ? "Tarihi geçmiş"
                        : v.NextDoseDate.Value == today
                            ? "Bugün"
                            : "Yaklaşan doz"
            }).ToList();

            return new
            {
                success = true,
                petName = pet.Name,
                count = result.Count,
                message = result.Count == 0
                    ? "Bu hayvana ait aşı kaydı bulunmamaktadır."
                    : "Aşı takvimi başarıyla listelendi.",
                vaccinations = result
            };
        }
    }
}