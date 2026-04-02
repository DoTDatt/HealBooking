using System.Text;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;

namespace HealthBookingWeb.Services
{
    public class ChatGPTService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public ChatGPTService(IConfiguration configuration)
        {
            _apiKey = configuration["OpenAI:ApiKey"];
            _httpClient = new HttpClient();
        }

        public async Task<string> GetResponse(string prompt)
        {
            var requestBody = new
            {
                model = "gpt-3.5-turbo",
                messages = new[]
                {
            new { role = "system", content = "Bạn là bác sĩ tổng quát tư vấn sức khỏe." },
            new { role = "user", content = prompt }
        }
            };

            var requestJson = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            // 📌 In ra phản hồi của OpenAI để kiểm tra nếu cần
            Console.WriteLine("🔎 OpenAI RESPONSE JSON: " + responseJson);

            using var doc = JsonDocument.Parse(responseJson);

            if (doc.RootElement.TryGetProperty("choices", out var choices))
            {
                var result = choices[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();
                return result.Trim();
            }
            else if (doc.RootElement.TryGetProperty("error", out var error))
            {
                var message = error.GetProperty("message").GetString();
                return $"⚠️ Lỗi từ OpenAI: {message}";
            }
            else
            {
                return "⚠️ Phản hồi không hợp lệ từ chatbot.";
            }
        }

    }
}
