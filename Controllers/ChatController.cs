using AquantaWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace AquantaWeb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly OpenRouterChatService _chatService;

        public ChatController(OpenRouterChatService chatService)
        {
            _chatService = chatService;
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Message))
            {
                return BadRequest(new { error = "Mesaj boş olamaz." });
            }

            try
            {
                var response = await _chatService.GetChatResponseAsync(request.Message);
                return Ok(new { answer = response });
            }
            catch (Exception ex)
            {
                // Hata durumunda detaylı loglama yapılabilir.
                return StatusCode(500, new { error = "Bir hata oluştu. Lütfen daha sonra tekrar deneyin.", details = ex.Message });
            }
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }
}
