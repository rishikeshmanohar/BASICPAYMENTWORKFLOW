using System.Text.Json.Serialization;

namespace BasicPaymentWorkflow.Models
{
    public class CloverTender
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("labelKey")]
        public string LabelKey { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;
    }

    public class CloverTenderListResponse
    {
        [JsonPropertyName("elements")]
        public List<CloverTender> Elements { get; set; } = new();
    }
}