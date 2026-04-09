using BasicPaymentWorkflow.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BasicPaymentWorkflow.Controllers
{
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly CloverAuthService _cloverAuthService;
        private readonly IWebHostEnvironment _environment;

        public AuthController(
            CloverAuthService cloverAuthService,
            IWebHostEnvironment environment)
        {
            _cloverAuthService = cloverAuthService;
            _environment = environment;
        }

        [HttpGet("/auth/callback")]
        public async Task<IActionResult> Callback(
            [FromQuery(Name = "code")] string code,
            [FromQuery(Name = "merchant_id")] string merchantId)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return BadRequest(new
                {
                    error = "Authorization code is missing."
                });
            }

            try
            {
                var tokenResponse =
                    await _cloverAuthService.ExchangeCodeForTokenAsync(code);

                if (tokenResponse == null ||
                    string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
                {
                    return BadRequest(new
                    {
                        error = "Failed to retrieve access token."
                    });
                }

                var tokenPath = Path.Combine(
                    _environment.ContentRootPath,
                    "token.json");

                var tokenJson = JsonSerializer.Serialize(
                    tokenResponse,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                await System.IO.File.WriteAllTextAsync(
                    tokenPath,
                    tokenJson);

                return Ok(new
                {
                    message = "OAuth successful. Access token saved.",
                    merchantId = string.IsNullOrWhiteSpace(tokenResponse.MerchantId)
                        ? merchantId
                        : tokenResponse.MerchantId
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = ex.Message
                });
            }
        }
    }
}
