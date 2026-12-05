using API.DTOs.Payments;
using Application.Payments;
using Domain.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace API.Controllers.UserControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymobWebhookService _webhookService;

        public PaymentController(IPaymobWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> HandleWebhookAsync(
            [FromQuery] string? hmac, [FromBody] PaymobWebhookRequest request)
        {
            if (string.IsNullOrWhiteSpace(hmac))
                return BadRequest("Missing HMAC.");

            if (request.Obj.ValueKind != JsonValueKind.Object)
                return BadRequest("Invalid webhook payload.");

            var callback = JsonSerializer.Deserialize<PaymobCallback>(
                request.Obj.GetRawText(),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            // Extract Paymob's nested order ID.
            if (!request.Obj.TryGetProperty("order", out var order) ||
                !order.TryGetProperty("id", out var orderId) ||
                 orderId.ValueKind != JsonValueKind.Number ||
                !orderId.TryGetInt32(out var parsedOrderId))
            {
                return BadRequest("Missing Paymob order ID.");
            }

            callback.OrderId = parsedOrderId;

            if (request.Obj.TryGetProperty("source_data", out var sourceData))
            {
                if (sourceData.TryGetProperty("pan", out var pan))
                    callback.SourceDataPan = pan.GetString() ?? string.Empty;

                if (sourceData.TryGetProperty("sub_type", out var subType))
                    callback.SourceDataSubType = subType.GetString() ?? string.Empty;

                if (sourceData.TryGetProperty("type", out var type))
                    callback.SourceDataType = type.GetString() ?? string.Empty;
            }


            await _webhookService.ProcessWebhookAsync(hmac, callback);

            return Ok();
        }
    }
}
