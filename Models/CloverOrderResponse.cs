using System.Text.Json.Serialization;

namespace BasicPaymentWorkflow.Models
{
    public class CloverOrderResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }
}