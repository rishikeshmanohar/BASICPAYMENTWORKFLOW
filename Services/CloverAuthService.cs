using System.Text.Json;
using BasicPaymentWorkflow.Models;
using Microsoft.Extensions.Options;

namespace BasicPaymentWorkflow.Services;

public class CloverAuthService
{
    private readonly HttpClient _httpClient;
    private readonly CloverSettings _settings;

    public CloverAuthService(HttpClient httpClient, IOptions<CloverSettings> settings)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
    }

    public async Task<CloverTokenResponse?> ExchangeCodeForTokenAsync(string code)
    {
        _settings.EnsureAuthConfig();

        var requestBody = new Dictionary<string, string>
        {
            { "client_id", _settings.ResolvedClientId },
            { "client_secret", _settings.ResolvedClientSecret },
            { "code", code }
        };

        if (!string.IsNullOrWhiteSpace(_settings.ResolvedRedirectUri))
        {
            requestBody["redirect_uri"] = _settings.ResolvedRedirectUri;
        }

        var content = new FormUrlEncodedContent(requestBody);

        var response = await _httpClient.PostAsync(_settings.ResolvedTokenUrl, content);
        var responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Token exchange failed: {response.StatusCode} - {responseText}");
        }

        var tokenResponse = JsonSerializer.Deserialize<CloverTokenResponse>(
            responseText,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (tokenResponse != null)
        {
            tokenResponse.IssuedAtUtc = DateTimeOffset.UtcNow;
        }

        return tokenResponse;
    }
}
