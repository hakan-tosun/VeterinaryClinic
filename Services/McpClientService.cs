using ModelContextProtocol.Client;
using System.Text.Json;

namespace VeterinaryClinic.Services
{
    public class McpClientService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public McpClientService(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<McpClient> ConnectAsync()
        {
            var context = _httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException(
                    "Kullanıcı oturumu bulunamadı.");

            if (context.User.Identity?.IsAuthenticated != true ||
                !context.User.IsInRole("Member"))
            {
                throw new UnauthorizedAccessException(
                    "Bu işlem için üye girişi gereklidir.");
            }

            var cookie = context.Request.Headers.Cookie.ToString();

            var transport = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Name = "VeterinaryClinic",
                    Endpoint = new Uri("https://localhost:7198/mcp"),
                    TransportMode = HttpTransportMode.StreamableHttp,
                    AdditionalHeaders = new Dictionary<string, string>
                    {
                        ["Cookie"] = cookie
                    }
                });

            return await McpClient.CreateAsync(transport);
        }

        public async Task<string> ExecuteReadToolAsync(
            string toolName,
            JsonElement arguments)
        {
            // Şimdilik yalnızca veri okuyan araçlara izin veriyoruz.
            if (toolName != "asi_takvimi" &&
                toolName != "uygun_saatler")
            {
                throw new InvalidOperationException(
                    "Bu aracın çalıştırılmasına izin verilmiyor.");
            }

            await using var client = await ConnectAsync();

            var parameters = arguments.EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => (object?)property.Value.Clone());

            var result = await client.CallToolAsync(
                toolName,
                parameters);

            return JsonSerializer.Serialize(result);
        }

        public async Task<string> ExecuteAppointmentToolAsync(
            JsonElement arguments)
        {
            await using var client = await ConnectAsync();

            var parameters = arguments.EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => (object?)property.Value.Clone());

            var result = await client.CallToolAsync(
                "randevu_olustur",
                parameters);

            return JsonSerializer.Serialize(result);
        }

    }
}