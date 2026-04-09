using System.Text.Json.Serialization;

namespace BasicPaymentWorkflow.Models
{
    public class CloverPaymentStatusResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("result")]
        public string Result { get; set; } = string.Empty;

        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public long Amount { get; set; }
    }
}