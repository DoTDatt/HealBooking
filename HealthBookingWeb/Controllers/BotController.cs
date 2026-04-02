using HealthBookingWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

public class BotController : Controller
{
    private readonly IGroqService _groqService;
    private readonly ILogger<BotController> _logger;

    public BotController(IGroqService groqService, ILogger<BotController> logger)
    {
        _groqService = groqService;
        _logger = logger;
    }

    /// <summary>
    /// Hiển thị trang chat
    /// </summary>
    [HttpGet]
    public IActionResult Chat()
    {
        return View();
    }

    /// <summary>
    /// Xử lý tin nhắn chat thông thường
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Chat(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            ViewBag.Error = "Vui lòng nhập tin nhắn";
            return View();
        }

        try
        {
            _logger.LogInformation("User question: {Message}", message);

            var response = await _groqService.GetResponseAsync(message);

            ViewBag.UserMessage = message;
            ViewBag.BotResponse = response;
            ViewBag.Success = true;

            _logger.LogInformation("Bot responded successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message: {Message}", message);
            ViewBag.Error = "Đã xảy ra lỗi. Vui lòng thử lại sau.";
        }

        return View();
    }

    /// <summary>
    /// API endpoint cho AJAX calls - Trả về JSON
    /// </summary>
    [HttpPost]
    [Route("api/bot/chat")]
    public async Task<IActionResult> ChatApi([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Message))
        {
            return BadRequest(new
            {
                success = false,
                error = "Tin nhắn không được để trống"
            });
        }

        try
        {
            _logger.LogInformation("API Chat request: {Message}", request.Message);

            var response = await _groqService.GetResponseAsync(request.Message);

            return Json(new
            {
                success = true,
                response = response,
                timestamp = DateTime.Now.ToString("HH:mm")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ChatApi: {Message}", request.Message);
            return Json(new
            {
                success = false,
                error = "Lỗi hệ thống. Vui lòng thử lại sau."
            });
        }
    }

    /// <summary>
    /// Tư vấn sức khỏe chuyên biệt
    /// </summary>
    [HttpPost]
    [Route("api/bot/health-advice")]
    public async Task<IActionResult> HealthAdvice([FromBody] HealthAdviceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Symptoms))
        {
            return BadRequest(new
            {
                success = false,
                error = "Vui lòng mô tả triệu chứng"
            });
        }

        try
        {
            _logger.LogInformation("Health advice request: {Symptoms}", request.Symptoms);

            var advice = await _groqService.GetHealthAdviceAsync(request.Symptoms);

            return Json(new
            {
                success = true,
                advice = advice,
                disclaimer = "⚠️ Đây chỉ là thông tin tham khảo. Vui lòng tham khảo ý kiến bác sĩ.",
                timestamp = DateTime.Now.ToString("HH:mm dd/MM/yyyy")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in HealthAdvice: {Symptoms}", request.Symptoms);
            return Json(new
            {
                success = false,
                error = "Không thể tư vấn lúc này. Vui lòng liên hệ bác sĩ trực tiếp."
            });
        }
    }

    /// <summary>
    /// Kiểm tra trạng thái bot
    /// </summary>
    [HttpGet]
    [Route("api/bot/status")]
    public async Task<IActionResult> BotStatus()
    {
        try
        {
            var isHealthy = await _groqService.CheckHealthAsync();
            var models = await _groqService.GetAvailableModelsAsync();

            return Json(new
            {
                healthy = isHealthy,
                status = isHealthy ? "online" : "offline",
                availableModels = models.Count,
                lastCheck = DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking bot status");
            return Json(new
            {
                healthy = false,
                status = "error",
                error = "Không thể kiểm tra trạng thái"
            });
        }
    }

    /// <summary>
    /// Lấy lịch sử chat (có thể lưu trong session hoặc database)
    /// </summary>
    [HttpGet]
    [Route("api/bot/history")]
    public IActionResult GetChatHistory()
    {
        try
        {
            // Lấy từ session (có thể mở rộng lưu vào database)
            var history = HttpContext.Session.GetString("ChatHistory");

            if (string.IsNullOrEmpty(history))
            {
                return Json(new { success = true, messages = new object[0] });
            }

            var messages = System.Text.Json.JsonSerializer.Deserialize<object[]>(history);
            return Json(new { success = true, messages = messages });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat history");
            return Json(new { success = false, error = "Không thể lấy lịch sử chat" });
        }
    }

    /// <summary>
    /// Xóa lịch sử chat
    /// </summary>
    [HttpPost]
    [Route("api/bot/clear-history")]
    public IActionResult ClearChatHistory()
    {
        try
        {
            HttpContext.Session.Remove("ChatHistory");
            return Json(new { success = true, message = "Đã xóa lịch sử chat" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing chat history");
            return Json(new { success = false, error = "Không thể xóa lịch sử" });
        }
    }

    /// <summary>
    /// Feedback về chất lượng câu trả lời
    /// </summary>
    [HttpPost]
    [Route("api/bot/feedback")]
    public IActionResult SubmitFeedback([FromBody] FeedbackRequest request)
    {
        try
        {
            _logger.LogInformation("User feedback: Rating={Rating}, Message={Message}",
                request.Rating, request.Message);

            // Có thể lưu vào database để cải thiện chất lượng

            return Json(new
            {
                success = true,
                message = "Cảm ơn phản hồi của bạn!"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting feedback");
            return Json(new
            {
                success = false,
                error = "Không thể gửi phản hồi"
            });
        }
    }
}

/// <summary>
/// Request models cho API endpoints
/// </summary>
public class ChatRequest
{
    public string Message { get; set; }
}

public class HealthAdviceRequest
{
    public string Symptoms { get; set; }
    public string Age { get; set; }
    public string Gender { get; set; }
    public string MedicalHistory { get; set; }
}

public class FeedbackRequest
{
    public int Rating { get; set; } // 1-5 stars
    public string Message { get; set; }
    public string ConversationId { get; set; }
}