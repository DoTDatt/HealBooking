using System;
using System.Text;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace HealthBookingWeb.Services
{
    public interface IGroqService
    {
        Task<string> GetResponseAsync(string prompt);
        Task<string> GetHealthAdviceAsync(string symptoms);
        Task<List<GroqModel>> GetAvailableModelsAsync();
        Task<bool> CheckHealthAsync();
    }

    public class GroqService : IGroqService, IDisposable
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        private readonly ILogger<GroqService> _logger;
        private readonly string _baseUrl = "https://api.groq.com/openai/v1";
        private readonly string _defaultModel = "llama3-8b-8192";

        public GroqService(IConfiguration configuration, ILogger<GroqService> logger)
        {
            _apiKey = configuration["Groq:ApiKey"]
                ?? throw new ArgumentException("Groq API Key không được cấu hình trong appsettings.json");

            _logger = logger;

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "HealthBookingWeb/1.0");
        }

        /// <summary>
        /// Gửi prompt tổng quát đến Groq AI
        /// </summary>
        public async Task<string> GetResponseAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return "⚠️ Vui lòng nhập câu hỏi";
            }

            try
            {
                var requestBody = new
                {
                    model = _defaultModel,
                    messages = new[]
                    {
                        new {
                            role = "system",
                            content = "Bạn là một bác sĩ tổng quát chuyên nghiệp, tư vấn sức khỏe bằng tiếng Việt. " +
                                    "Hãy trả lời một cách chính xác, dễ hiểu và luôn khuyến nghị khám bác sĩ khi cần thiết."
                        },
                        new { role = "user", content = prompt }
                    },
                    temperature = 0.7,
                    max_tokens = 1024,
                    top_p = 1.0,
                    stream = false
                };

                return await SendRequestAsync(requestBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gọi Groq API với prompt: {Prompt}", prompt);
                return "⚠️ Đã xảy ra lỗi khi xử lý yêu cầu. Vui lòng thử lại sau.";
            }
        }

        /// <summary>
        /// Tư vấn sức khỏe chuyên biệt dựa trên triệu chứng
        /// </summary>
        public async Task<string> GetHealthAdviceAsync(string symptoms)
        {
            if (string.IsNullOrWhiteSpace(symptoms))
            {
                return "⚠️ Vui lòng mô tả triệu chứng của bạn";
            }

            try
            {
                var requestBody = new
                {
                    model = _defaultModel,
                    messages = new[]
                    {
                        new {
                            role = "system",
                            content = "Bạn là bác sĩ tổng quát có kinh nghiệm. Khi bệnh nhân mô tả triệu chứng:\n" +
                                    "1. Phân tích triệu chứng một cách chuyên nghiệp\n" +
                                    "2. Đưa ra những nguyên nhân có thể\n" +
                                    "3. Khuyến nghị biện pháp sơ cứu/chăm sóc tại nhà nếu phù hợp\n" +
                                    "4. LUÔN khuyến nghị đến gặp bác sĩ nếu triệu chứng nghiêm trọng\n" +
                                    "5. Trả lời bằng tiếng Việt, dễ hiểu\n" +
                                    "6. KHÔNG chẩn đoán chắc chắn, chỉ đưa ra thông tin tham khảo"
                        },
                        new {
                            role = "user",
                            content = $"Tôi đang có những triệu chứng sau: {symptoms}. Xin tư vấn."
                        }
                    },
                    temperature = 0.5, // Giảm temperature để câu trả lời chính xác hơn
                    max_tokens = 1500,
                    top_p = 0.9,
                    stream = false
                };

                return await SendRequestAsync(requestBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tư vấn sức khỏe với triệu chứng: {Symptoms}", symptoms);
                return "⚠️ Không thể tư vấn lúc này. Vui lòng liên hệ bác sĩ trực tiếp.";
            }
        }

        /// <summary>
        /// Lấy danh sách các model có sẵn
        /// </summary>
        public async Task<List<GroqModel>> GetAvailableModelsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/models");
                var responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(responseJson);
                    var models = new List<GroqModel>();

                    if (doc.RootElement.TryGetProperty("data", out var dataArray))
                    {
                        foreach (var model in dataArray.EnumerateArray())
                        {
                            models.Add(new GroqModel
                            {
                                Id = model.GetProperty("id").GetString(),
                                Object = model.GetProperty("object").GetString(),
                                Created = model.TryGetProperty("created", out var created)
                                    ? DateTimeOffset.FromUnixTimeSeconds(created.GetInt64()).DateTime
                                    : DateTime.Now,
                                OwnedBy = model.TryGetProperty("owned_by", out var owner)
                                    ? owner.GetString()
                                    : "groq"
                            });
                        }
                    }

                    return models;
                }
                else
                {
                    _logger.LogWarning("Không thể lấy danh sách models: {StatusCode}", response.StatusCode);
                    return new List<GroqModel>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách models");
                return new List<GroqModel>();
            }
        }

        /// <summary>
        /// Kiểm tra tình trạng hoạt động của Groq API
        /// </summary>
        public async Task<bool> CheckHealthAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/models");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Groq API health check failed");
                return false;
            }
        }

        /// <summary>
        /// Gửi request chung đến Groq API
        /// </summary>
        private async Task<string> SendRequestAsync(object requestBody)
        {
            var requestJson = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

            _logger.LogInformation("Gửi request đến Groq API: {Model}",
                requestBody.GetType().GetProperty("model")?.GetValue(requestBody));

            var response = await _httpClient.PostAsync($"{_baseUrl}/chat/completions", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            // Log response để debug
            _logger.LogDebug("Groq API Response: {Response}", responseJson);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Groq API Error: {StatusCode} - {Response}",
                    response.StatusCode, responseJson);
                return $"⚠️ Lỗi API ({response.StatusCode}): {response.ReasonPhrase}";
            }

            return ParseResponse(responseJson);
        }

        /// <summary>
        /// Parse response từ Groq API
        /// </summary>
        private string ParseResponse(string responseJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseJson);

                if (doc.RootElement.TryGetProperty("choices", out var choices) &&
                    choices.GetArrayLength() > 0)
                {
                    var choice = choices[0];
                    if (choice.TryGetProperty("message", out var message) &&
                        message.TryGetProperty("content", out var content))
                    {
                        var result = content.GetString()?.Trim();

                        if (string.IsNullOrEmpty(result))
                        {
                            return "⚠️ AI không thể tạo phản hồi cho câu hỏi này";
                        }

                        return result;
                    }
                }
                else if (doc.RootElement.TryGetProperty("error", out var error))
                {
                    var errorMessage = error.TryGetProperty("message", out var msg)
                        ? msg.GetString()
                        : "Unknown error";
                    var errorType = error.TryGetProperty("type", out var type)
                        ? type.GetString()
                        : "unknown";

                    _logger.LogError("Groq API Error: {Type} - {Message}", errorType, errorMessage);

                    return errorType switch
                    {
                        "insufficient_quota" => "⚠️ Đã hết quota API. Vui lòng thử lại sau.",
                        "rate_limit_exceeded" => "⚠️ Gửi yêu cầu quá nhanh. Vui lòng chờ một chút.",
                        "invalid_request_error" => "⚠️ Yêu cầu không hợp lệ. Vui lòng thử lại.",
                        _ => $"⚠️ Lỗi từ AI: {errorMessage}"
                    };
                }

                return "⚠️ Phản hồi không hợp lệ từ AI";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Lỗi parse JSON response: {Response}", responseJson);
                return "⚠️ Lỗi xử lý dữ liệu từ AI";
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    /// <summary>
    /// Model thông tin về Groq AI models
    /// </summary>
    public class GroqModel
    {
        public string Id { get; set; }
        public string Object { get; set; }
        public DateTime Created { get; set; }
        public string OwnedBy { get; set; }
    }

    /// <summary>
    /// Response model cho API endpoints
    /// </summary>
    public class GroqResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public object Data { get; set; }
        public string Error { get; set; }
    }
}