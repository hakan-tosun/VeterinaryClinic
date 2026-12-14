using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using VeterinaryClinic.Services;
using VeterinaryClinic.DTOs;
using System.Globalization;
using System.Security.Claims;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Member")]
    public class AssistantController : Controller
    {
        private readonly AiAssistantService _aiService;
        private readonly McpClientService _mcpService;
        private readonly ChatHistoryService _historyService;
        private readonly AppointmentService _appointmentService;
        private readonly PendingAppointmentService _pendingService;

        public AssistantController(
            AiAssistantService aiService,
            McpClientService mcpService,
            ChatHistoryService historyService,
            AppointmentService appointmentService,
            PendingAppointmentService pendingService)
        {
            _aiService = aiService;
            _mcpService = mcpService;
            _historyService = historyService;
            _appointmentService = appointmentService;
            _pendingService = pendingService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Lütfen bir mesaj yazınız."
                });
            }

            message = message.Trim();

            if (message.Length > 1000)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mesaj en fazla 1000 karakter olabilir."
                });
            }

            try
            {
                var pendingAppointment = _pendingService.Get();

                bool isConfirmation = string.Equals(
                    message, "Onaylıyorum",
                    StringComparison.CurrentCultureIgnoreCase);

                bool isCancellation = string.Equals(
                    message, "Vazgeçtim",
                    StringComparison.CurrentCultureIgnoreCase);

                if (isConfirmation || isCancellation)
                {
                    string confirmationReply;

                    if (pendingAppointment == null)
                    {
                        confirmationReply =
                            "Onay bekleyen bir randevunuz bulunmuyor.";
                    }
                    else if (isCancellation)
                    {
                        _pendingService.Clear();

                        confirmationReply =
                            "Randevu oluşturma işleminden vazgeçildi.";
                    }
                    else
                    {
                        confirmationReply =
                            await ConfirmAppointmentAsync(
                                pendingAppointment);
                    }

                    _historyService.AddMessage("user", message);

                    _historyService.AddMessage(
                        "model", confirmationReply);

                    return Json(new
                    {
                        success = true,
                        message = confirmationReply
                    });
                }

                // Yeni bir mesaj eski randevu teklifini geçersiz kılar.
                if (pendingAppointment != null)
                {
                    _pendingService.Clear();
                }

                var history = _historyService.GetHistory();

                var services =
                    await _appointmentService.GetServicesAsync();

                var clinicContext = string.Join("\n",
                    services.Select(service =>
                        $"Hizmet ID: {service.Id}, " +
                        $"Hizmet adı: {service.Name}"));

                await using var client =
                    await _mcpService.ConnectAsync();

                var tools = await client.ListToolsAsync();

                var result = await _aiService.SelectToolAsync(
                    message,
                    tools,
                    clinicContext,
                    history);

                var parts = result
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts");

                string reply = string.Empty;

                JsonElement? availableSlots = null;

                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty(
                        "functionCall", out var functionCall))
                    {
                        var toolName = functionCall
                            .GetProperty("name").GetString();

                        System.Diagnostics.Debug.WriteLine(
                            $"Seçilen MCP aracı: {toolName}");

                        if (toolName == "randevu_olustur")
                        {
                            reply = await PrepareAppointmentAsync(
                                functionCall.GetProperty("args"));

                            break;
                        }

                        if (toolName != "asi_takvimi" &&
                            toolName != "uygun_saatler")
                        {
                            reply = "Bu işlem desteklenmiyor.";
                            break;
                        }

                        var arguments =
                            functionCall.GetProperty("args");

                        var toolResult =
                            await _mcpService.ExecuteReadToolAsync(
                                toolName, arguments);

                        if (toolName == "uygun_saatler")
                        {
                            using var mcpJson = JsonDocument.Parse(toolResult);

                            var content = mcpJson.RootElement
                                .GetProperty("content")[0]
                                .GetProperty("text")
                                .GetString();

                            if (!string.IsNullOrEmpty(content))
                            {
                                using var slotJson = JsonDocument.Parse(content);

                                if (slotJson.RootElement.TryGetProperty(
                                    "availableSlots", out var slots) &&
                                    slots.ValueKind == JsonValueKind.Array)
                                {
                                    var filteredSlots = slots.EnumerateArray()
                                        .Where(slot =>
                                        {
                                            var startTime = slot
                                                .GetProperty("startTime")
                                                .GetDateTime();

                                            if (message.Contains(
                                                "öğleden sonra",
                                                StringComparison.CurrentCultureIgnoreCase))
                                            {
                                                return startTime.Hour >= 12;
                                            }

                                            if (message.Contains(
                                                "sabah",
                                                StringComparison.CurrentCultureIgnoreCase) ||
                                                message.Contains(
                                                "öğleden önce",
                                                StringComparison.CurrentCultureIgnoreCase))
                                            {
                                                return startTime.Hour < 12;
                                            }

                                            return true;
                                        })
                                        .ToList();

                                    availableSlots = JsonSerializer.SerializeToElement(
                                        filteredSlots);

                                    if (filteredSlots.Count == 0)
                                    {
                                        reply = "Belirttiğiniz zaman aralığında " +
                                            "müsait randevu bulunmamaktadır.";

                                        break;
                                    }
                                }
                            }
                        }

                        reply =
                            await _aiService.GenerateFinalResponseAsync(
                                message,
                                result,
                                toolResult,
                                tools,
                                history);

                        break;
                    }

                    if (part.TryGetProperty("thought", out var thought)
                        && thought.ValueKind == JsonValueKind.True)
                    {
                        continue;
                    }

                    if (part.TryGetProperty("text", out var text))
                    {
                        reply += text.GetString();
                    }
                }

                if (string.IsNullOrWhiteSpace(reply))
                {
                    reply = "Şu anda yanıt oluşturamadım.";
                }

                _historyService.AddMessage("user", message);

                var historyReply = reply;

                if (availableSlots.HasValue &&
                    availableSlots.Value.GetArrayLength() > 0)
                {
                    historyReply += "\n\nMüsait randevu verileri:\n" +
                        availableSlots.Value.GetRawText();
                }

                _historyService.AddMessage("model", historyReply);

                return Json(new
                {
                    success = true,
                    message = reply,
                    availableSlots = availableSlots
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.ToString());

                return StatusCode(500, new
                {
                    success = false,
                    message = "Asistan şu anda yanıt veremiyor. " +
                        "Lütfen tekrar deneyiniz."
                });
            }
        }

        private async Task<string> PrepareAppointmentAsync(
    JsonElement arguments)
        {
            _pendingService.Clear();

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return "Kullanıcı oturumu bulunamadı.";
            }

            var petName = arguments
                .GetProperty("hayvanAdi").GetString() ?? "";

            var serviceId = arguments
                .GetProperty("hizmetId").GetInt32();

            var veterinarianId = arguments
                .GetProperty("veterinerId").GetInt32();

            var date = arguments
                .GetProperty("tarih").GetString() ?? "";

            var time = arguments
                .GetProperty("saat").GetString() ?? "";

            // Tarih ve saat formatını kontrol et.
            if (!DateOnly.TryParseExact(
                date,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var appointmentDate) ||

                !TimeOnly.TryParseExact(
                time,
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var appointmentTime))
            {
                return "Geçersiz tarih veya saat bilgisi.";
            }

            // Geçmiş tarihe randevu alınmasını engelle.
            if (appointmentDate.ToDateTime(appointmentTime)
                <= DateTime.Now)
            {
                return "Geçmiş bir tarih veya saat için " +
                    "randevu oluşturulamaz.";
            }

            // Evcil hayvanın kullanıcıya ait olduğunu doğrula.
            var pets = await _appointmentService
                .GetUserPetsAsync(userId);

            var matchingPets = pets.Where(p =>
                string.Equals(
                    p.Name,
                    petName.Trim(),
                    StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            if (matchingPets.Count != 1)
            {
                return "Evcil hayvan bilgisi doğrulanamadı. " +
                    "Lütfen hayvanınızın adını kontrol ediniz.";
            }

            var pet = matchingPets[0];

            // Hizmet bilgilerini doğrula.
            var services = await _appointmentService
                .GetServicesAsync();

            var service = services.FirstOrDefault(
                s => s.Id == serviceId);

            if (service == null)
            {
                return "Belirtilen hizmet bulunamadı.";
            }

            // Seçilen saatin hâlâ müsait olduğunu doğrula.
            var slots = await _appointmentService
                .GetAvailableSlotsAsync(
                    serviceId, appointmentDate);

            var selectedSlot = slots.FirstOrDefault(s =>
                s.VeterinarianId == veterinarianId &&
                s.StartTime ==
                    appointmentDate.ToDateTime(appointmentTime));

            if (selectedSlot == null)
            {
                return "Seçtiğiniz randevu saati müsait değil. " +
                    "Lütfen başka bir saat seçiniz.";
            }

            // Randevuyu kullanıcı onayına kadar sakla.
            _pendingService.Save(new PendingAppointmentDto
            {
                PetName = pet.Name,
                ServiceId = serviceId,
                VeterinarianId = veterinarianId,
                Date = date,
                Time = time
            });

            return $"""
        Randevu bilgilerinizi kontrol ediniz:

        Evcil hayvan: {pet.Name}
        Hizmet: {service.Name}
        Veteriner: {selectedSlot.VeterinarianName}
        Tarih: {appointmentDate:dd.MM.yyyy}
        Saat: {time}
        Süre: {service.DurationInMinutes} dakika
        Ücret: {service.Price:N2} TL

        Randevuyu oluşturmayı onaylıyor musunuz?

        Onaylamak için "Onaylıyorum",
        vazgeçmek için "Vazgeçtim" yazabilirsiniz.
        """;
        }

        private async Task<string> ConfirmAppointmentAsync(
    PendingAppointmentDto appointment)
        {
            var arguments = JsonSerializer.SerializeToElement(new
            {
                hayvanAdi = appointment.PetName,
                hizmetId = appointment.ServiceId,
                veterinerId = appointment.VeterinarianId,
                tarih = appointment.Date,
                saat = appointment.Time
            });

            // Aynı onayın tekrar kullanılmasını önle.
            _pendingService.Clear();

            var toolResult = await _mcpService
                .ExecuteAppointmentToolAsync(arguments);

            using var mcpJson = JsonDocument.Parse(toolResult);

            var content = mcpJson.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrEmpty(content))
            {
                return "Randevu işleminin sonucu doğrulanamadı. " +
                    "Randevularım sayfasını kontrol ediniz.";
            }

            using var resultJson = JsonDocument.Parse(content);

            var result = resultJson.RootElement;

            if (result.TryGetProperty("success", out var success) &&
                success.ValueKind == JsonValueKind.True)
            {
                return $"""
            Randevunuz başarıyla oluşturuldu!

            Evcil hayvan: {appointment.PetName}
            Tarih: {appointment.Date}
            Saat: {appointment.Time}
            Durum: Veteriner onayı bekleniyor.

            Randevularım sayfasından takip edebilirsiniz.
            """;
            }

            if (result.TryGetProperty("message", out var message))
            {
                return message.GetString()
                    ?? "Randevu oluşturulamadı.";
            }

            return "Randevu oluşturulamadı.";
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearHistory()
        {
            _historyService.ClearHistory();
            _pendingService.Clear();

            return Json(new
            {
                success = true
            });
        }
    }
}