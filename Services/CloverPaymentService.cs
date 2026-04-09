using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BasicPaymentWorkflow.Models;
using Microsoft.Extensions.Options;

namespace BasicPaymentWorkflow.Services;


public class CloverPaymentService
{
    private enum AccessTokenSource
    {
        TokenFile,
        SettingsFallback
    }

    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            PropertyNameCaseInsensitive = true
        };

    private readonly HttpClient _httpClient;
    private readonly CloverSettings _settings;
    private readonly IWebHostEnvironment _environment;

    public CloverPaymentService(
        HttpClient httpClient,
        IOptions<CloverSettings> settings,
        IWebHostEnvironment environment)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _environment = environment;
    }

    public async Task<CloverOrderResponse?> CreateOrderAsync(
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        var request = CreateAuthorizedRequest(HttpMethod.Post, "orders", token.AccessToken);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var responseText = await SendCloverRequestAsync(
            request,
            "Create order",
            token.Source,
            cancellationToken);

        return JsonSerializer.Deserialize<CloverOrderResponse>(responseText, JsonOptions);
    }

    public async Task<CloverLineItemResponse?> AddLineItemAsync(
        string orderId,
        string description,
        long amount,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new ArgumentException("Order ID is required.", nameof(orderId));
        }

        var token = await GetAccessTokenAsync(cancellationToken);
        var requestBody = new
        {
            name = description,
            price = amount
        };

        var requestJson = JsonSerializer.Serialize(requestBody);
        var request = CreateAuthorizedRequest(
            HttpMethod.Post,
            $"orders/{orderId}/line_items",
            token.AccessToken);
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var responseText = await SendCloverRequestAsync(
            request,
            "Add line item",
            token.Source,
            cancellationToken);

        return JsonSerializer.Deserialize<CloverLineItemResponse>(responseText, JsonOptions);
    }

    public async Task<CloverTender?> GetFirstTenderAsync(
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        return await GetFirstTenderAsync(
            token.AccessToken,
            token.Source,
            cancellationToken);
    }

    public async Task<CloverPaymentResponse?> CreatePaymentAsync(
        string orderId,
        long amount,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new ArgumentException("Order ID is required.", nameof(orderId));
        }

        var token = await GetAccessTokenAsync(cancellationToken);
        var tender = await GetFirstTenderAsync(
            token.AccessToken,
            token.Source,
            cancellationToken);

        if (tender == null || string.IsNullOrWhiteSpace(tender.Id))
        {
            throw new Exception("No tender found for this merchant.");
        }

        var requestBody = new
        {
            amount,
            currency = "USD",
            order = new { id = orderId },
            tender = new { id = tender.Id }
        };

        var requestJson = JsonSerializer.Serialize(requestBody);
        var request = CreateAuthorizedRequest(HttpMethod.Post, "payments", token.AccessToken);
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var responseText = await SendCloverRequestAsync(
            request,
            "Create payment",
            token.Source,
            cancellationToken);

        return JsonSerializer.Deserialize<CloverPaymentResponse>(responseText, JsonOptions);
    }

    public async Task<CloverPaymentStatusResponse?> GetPaymentStatusAsync(
        string paymentId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paymentId))
        {
            throw new ArgumentException("Payment ID is required.", nameof(paymentId));
        }

        var token = await GetAccessTokenAsync(cancellationToken);
        var request = CreateAuthorizedRequest(
            HttpMethod.Get,
            $"payments/{paymentId}",
            token.AccessToken);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                BuildUnauthorizedMessage(token.Source));
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Get payment status failed: {(int)response.StatusCode} {response.StatusCode} - {responseText}");
        }

        return JsonSerializer.Deserialize<CloverPaymentStatusResponse>(
            responseText,
            JsonOptions);
    }

    private async Task<CloverTender?> GetFirstTenderAsync(
        string accessToken,
        AccessTokenSource tokenSource,
        CancellationToken cancellationToken = default)
    {
        var request = CreateAuthorizedRequest(HttpMethod.Get, "tenders", accessToken);

        var responseText = await SendCloverRequestAsync(
            request,
            "Get tenders",
            tokenSource,
            cancellationToken);

        var tenderList = JsonSerializer.Deserialize<CloverTenderListResponse>(
            responseText,
            JsonOptions);

        return tenderList?.Elements?.FirstOrDefault();
    }

    public async Task<string> LogTransactionAsync(object data)
    {
        var logsDir = Path.Combine(_environment.ContentRootPath, "Logs");
        Directory.CreateDirectory(logsDir);

        var filePath = Path.Combine(
            logsDir,
            $"transaction-{DateTime.Now:yyyyMMddHHmmss}.json");

        var json = JsonSerializer.Serialize(
            data,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private async Task<(string AccessToken, AccessTokenSource Source)> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        var tokenPath = Path.Combine(_environment.ContentRootPath, "token.json");

        if (File.Exists(tokenPath))
        {
            CloverTokenResponse? token;

            try
            {
                var tokenJson = await File.ReadAllTextAsync(tokenPath, cancellationToken);
                token = JsonSerializer.Deserialize<CloverTokenResponse>(tokenJson, JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    "token.json is malformed. Delete token.json and re-run OAuth. " +
                    "If you want to use Clover:AccessToken fallback instead, remove token.json first.",
                    ex);
            }

            if (token == null || string.IsNullOrWhiteSpace(token.AccessToken))
            {
                throw new InvalidOperationException(
                    "token.json exists but does not contain a valid access token. " +
                    "Re-run OAuth to regenerate token.json. " +
                    "If you want to use Clover:AccessToken fallback instead, remove token.json first.");
            }

            return (token.AccessToken, AccessTokenSource.TokenFile);
        }

        if (!string.IsNullOrWhiteSpace(_settings.ResolvedAccessToken))
        {
            return (_settings.ResolvedAccessToken, AccessTokenSource.SettingsFallback);
        }

        throw new InvalidOperationException(
            "No Clover access token found. Use OAuth to generate token.json or set Clover:AccessToken.");
    }

    private HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string relativePath,
        string accessToken)
    {
        _settings.EnsurePaymentConfig();

        var merchantId = _settings.ResolvedMerchantId;
        var baseUrl = _settings.ResolvedBaseUrl.TrimEnd('/');
        var requestUrl = $"{baseUrl}/merchants/{merchantId}/{relativePath}";

        var request = new HttpRequestMessage(method, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            accessToken);
        return request;
    }

    private async Task<string> SendCloverRequestAsync(
        HttpRequestMessage request,
        string operationName,
        AccessTokenSource tokenSource,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                BuildUnauthorizedMessage(tokenSource));
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"{operationName} failed: {(int)response.StatusCode} {response.StatusCode} - {responseText}");
        }

        return responseText;
    }

    private static string BuildUnauthorizedMessage(AccessTokenSource source)
    {
        if (source == AccessTokenSource.SettingsFallback)
        {
            return "Clover fallback token (Clover:AccessToken) is invalid. Re-run OAuth to generate token.json, then retry.";
        }

        return "Clover access token in token.json is invalid or expired. Re-run OAuth to refresh token.json, then retry.";
    }
}
