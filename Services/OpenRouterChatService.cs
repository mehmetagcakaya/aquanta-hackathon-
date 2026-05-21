using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AquantaWeb.Services
{
    public class OpenRouterChatService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public OpenRouterChatService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<string> GetChatResponseAsync(string userMessage)
        {
            var apiKey = _configuration["OpenRouterApi:ApiKey"];
            var endpoint = _configuration["OpenRouterApi:Endpoint"] ?? "https://openrouter.ai/api/v1/chat/completions";
            var model = _configuration["OpenRouterApi:Model"] ?? "openai/gpt-5.5";

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model = model,
                messages = new[]
                {
                    new { role = "system", content = "Sen katı kuralları olan bir soru-cevap asistanısın. Sadece kullanıcının sorduğu soruya doğrudan, kısa ve net bir cevap ver. Asla yorum yapma, sohbet başlatma, hal hatır sorma veya sorulmayan ekstra bilgileri sunma." },
                    new { role = "user", content = userMessage }
                },
                max_tokens = 200
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseJson);
            
            var answer = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return answer ?? string.Empty;
        }
    }
}
