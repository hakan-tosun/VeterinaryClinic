using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VeterinaryClinic.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace VeterinaryClinic.McpTools
{
    [McpServerToolType]
    public class AppointmentTools
    {
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Seçilen hizmet ve tarih için uygun veterinerleri ve randevu saatlerini listeler.")]
        public static async Task<object> GetAvailableSlots(
            AppointmentService appointmentService,
            ClaimsPrincipal user,

            [Description("Randevu alınacak hizmetin ID değeri.")]
            int hizmetId,

            [Description("Randevu tarihi. YYYY-MM-DD formatında girilmelidir.")]
            string tarih)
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

            if (hizmetId <= 0 ||
                !await appointmentService.ServiceExistsAsync(hizmetId))
            {
                return new
                {
                    success = false,
                    message = "Geçerli bir hizmet seçilmelidir."
                };
            }

            if (!DateOnly.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            {
                return new
                {
                    success = false,
                    message = "Tarih YYYY-MM-DD formatında olmalıdır."
                };
            }

            if (date < DateOnly.FromDateTime(DateTime.Today))
            {
                return new
                {
                    success = false,
                    message = "Geçmiş bir tarih seçilemez."
                };
            }

            var slots = await appointmentService
                .GetAvailableSlotsAsync(hizmetId, date);

            return new
            {
                success = true,
                message = slots.Count == 0
                    ? "Seçilen tarihte uygun randevu bulunamadı."
                    : "Uygun randevu saatleri listelendi.",
                count = slots.Count,
                availableSlots = slots
            };
        }

        [McpServerTool(Name = "randevu_olustur", ReadOnly = false)]
        [Description("Kullanıcının onayı alındıktan sonra evcil hayvanı için yeni bir randevu oluşturur. Randevu veteriner onayı bekler.")]
        public static async Task<object> CreateAppointment(
            AppointmentService appointmentService,
            ClaimsPrincipal user,

            [Description("Evcil hayvanın adı.")]
            string hayvanAdi,

            [Description("Seçilen hizmetin ID değeri.")]
            int hizmetId,

            [Description("Seçilen veterinerin ID değeri.")]
            int veterinerId,

            [Description("Randevu tarihi. YYYY-MM-DD formatında.")]
            string tarih,

            [Description("Randevu saati. HH:mm formatında.")]
            string saat)
        {
            // Yetkilendirme kontrolü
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

            // Hayvan adı kontrolü
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return new
                {
                    success = false,
                    message = "Hayvan adı zorunludur."
                };
            }

            // Tarih formatı kontrolü
            if (!DateOnly.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            {
                return new
                {
                    success = false,
                    message = "Tarih YYYY-MM-DD formatında olmalıdır."
                };
            }

            // Saat formatı kontrolü
            if (!TimeOnly.TryParseExact(
                saat,
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var time))
            {
                return new
                {
                    success = false,
                    message = "Saat HH:mm formatında olmalıdır."
                };
            }

            // Kullanıcının kendi hayvanlarını getir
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

            var appointmentDate = date.ToDateTime(time);

            try
            {
                // Mevcut servis üzerinden randevu oluştur
                var error = await appointmentService
                    .CreateAppointmentAsync(
                        userId,
                        pet.Id,
                        hizmetId,
                        veterinerId,
                        appointmentDate);

                if (error != null)
                {
                    return new
                    {
                        success = false,
                        message = error
                    };
                }
            }
            catch (DbUpdateException)
            {
                return new
                {
                    success = false,
                    message = "Randevu kaydedilemedi. Lütfen tekrar deneyiniz."
                };
            }
            catch (SqlException)
            {
                return new
                {
                    success = false,
                    message = "Randevu işlemi tamamlanamadı."
                };
            }

            return new
            {
                success = true,
                message = "Randevunuz başarıyla oluşturuldu. Veteriner onayı bekleniyor.",
                petName = pet.Name,
                serviceId = hizmetId,
                veterinarianId = veterinerId,
                appointmentDate = appointmentDate,
                status = "Bekliyor"
            };
        }

    }
}