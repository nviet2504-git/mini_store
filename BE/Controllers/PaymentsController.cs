using Microsoft.AspNetCore.Mvc;
using PayOS.Models.Webhooks;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPayOsService _payOsService;

        public PaymentsController(IPayOsService payOsService)
        {
            _payOsService = payOsService;
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> Webhook([FromBody] Webhook webhookBody)
        {
            await _payOsService.HandleWebhookAsync(webhookBody);
            return Ok(new { success = true });
        }
    }
}
