using System.Text.Json.Serialization;

namespace Infrastructure.Payments.Paymob.DTOs
{
    public class PaymobIntentionResponse
    {
        public string Id { get; set; }

        [JsonPropertyName("intention_order_id")]
        public int IntentionOrderId { get; set; }

        [JsonPropertyName("client_secret")]
        public string ClientSecret { get; set; } = string.Empty;


        [JsonPropertyName("special_reference")]
        public string SpecialReference { get; set; } = string.Empty;
    }
}
