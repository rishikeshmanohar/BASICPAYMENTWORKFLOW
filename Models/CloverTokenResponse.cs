using System.Text.Json.Serialization;

namespace BasicPaymentWorkflow.Models;

public class CloverTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = string.Empty;

    [JsonPropertyName("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [JsonPropertyName("expires_in")]
    public int? ExpiresInSeconds { get; set; }

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("issued_at_utc")]
    public DateTimeOffset? IssuedAtUtc { get; set; }

    [JsonIgnore]
    public bool IsExpired =>
        ExpiresInSeconds.HasValue &&
        IssuedAtUtc.HasValue &&
        DateTimeOffset.UtcNow >= IssuedAtUtc.Value.AddSeconds(ExpiresInSeconds.Value);
}
