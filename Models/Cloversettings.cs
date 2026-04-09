namespace BasicPaymentWorkflow.Models;

public class CloverSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string TokenUrl { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;

    public string ResolvedClientId => Resolve(ClientId, "CLOVER_CLIENT_ID");
    public string ResolvedClientSecret => Resolve(ClientSecret, "CLOVER_CLIENT_SECRET");
    public string ResolvedMerchantId => Resolve(MerchantId, "CLOVER_MERCHANT_ID");
    public string ResolvedRedirectUri => Resolve(RedirectUri, "CLOVER_REDIRECT_URI");
    public string ResolvedTokenUrl => Resolve(TokenUrl, "CLOVER_TOKEN_URL");
    public string ResolvedBaseUrl => Resolve(BaseUrl, "CLOVER_BASE_URL");
    public string ResolvedAccessToken => Resolve(AccessToken, "CLOVER_ACCESS_TOKEN");

    public void EnsureAuthConfig()
    {
        if (string.IsNullOrWhiteSpace(ResolvedClientId) ||
            string.IsNullOrWhiteSpace(ResolvedClientSecret) ||
            string.IsNullOrWhiteSpace(ResolvedTokenUrl))
        {
            throw new InvalidOperationException(
                "Missing Clover OAuth configuration. Set CLOVER_CLIENT_ID, CLOVER_CLIENT_SECRET, and CLOVER_TOKEN_URL.");
        }
    }

    public void EnsurePaymentConfig()
    {
        if (string.IsNullOrWhiteSpace(ResolvedMerchantId) ||
            string.IsNullOrWhiteSpace(ResolvedBaseUrl))
        {
            throw new InvalidOperationException(
                "Missing Clover payment configuration. Set CLOVER_MERCHANT_ID and CLOVER_BASE_URL.");
        }
    }

    private static string Resolve(string configuredValue, string envVarName)
    {
        var envValue = Environment.GetEnvironmentVariable(envVarName);
        return string.IsNullOrWhiteSpace(envValue) ? configuredValue : envValue;
    }
}
