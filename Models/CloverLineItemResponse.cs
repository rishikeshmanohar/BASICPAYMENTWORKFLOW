using System.Text.Json.Serialization;

namespace BasicPaymentWorkflow.Models
{
    public class CloverLineItemResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }
}