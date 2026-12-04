using System.Text.Json;

namespace API.DTOs.Payments
{
    public class PaymobWebhookRequest
    {
        public JsonElement Obj { get; set; }
    }
}
