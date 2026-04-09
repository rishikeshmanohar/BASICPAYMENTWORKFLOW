using BasicPaymentWorkflow.Models;
using BasicPaymentWorkflow.Services;
using Microsoft.AspNetCore.Mvc;

namespace BasicPaymentWorkflow.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly CloverPaymentService _paymentService;

        public PaymentController(CloverPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout(
            [FromBody] CreateOrderRequest request,
            CancellationToken cancellationToken)
        {
            if (request.Amount <= 0)
            {
                return BadRequest(new
                {
                    error = "Amount must be greater than zero dollars."
                });
            }

            if (decimal.Round(request.Amount, 2) != request.Amount)
            {
                return BadRequest(new
                {
                    error = "Amount can have at most 2 decimal places."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Description))
            {
                return BadRequest(new
                {
                    error = "Description is required."
                });
            }

            try
            {
                var amountInCents = decimal.ToInt64(
                    decimal.Round(request.Amount * 100m, 0, MidpointRounding.AwayFromZero));

                var order = await _paymentService.CreateOrderAsync(cancellationToken);

                if (order == null)
                {
                    return StatusCode(500, new
                    {
                        error = "Order creation failed."
                    });
                }

                var lineItem = await _paymentService.AddLineItemAsync(
                    order.Id,
                    request.Description,
                    amountInCents,
                    cancellationToken);

                var payment = await _paymentService.CreatePaymentAsync(
                    order.Id,
                    amountInCents,
                    cancellationToken);

                CloverPaymentStatusResponse? paymentStatus = null;

                if (!string.IsNullOrWhiteSpace(payment?.Id))
                {
                    paymentStatus = await _paymentService.GetPaymentStatusAsync(
                        payment.Id,
                        cancellationToken);
                }

                var transactionLog = new
                {
                    orderId = order.Id,
                    lineItemId = lineItem?.Id,
                    amountDollars = request.Amount,
                    amountInCents,
                    description = request.Description,
                    paymentId = payment?.Id,
                    paymentResult = paymentStatus?.Result ?? payment?.Result,
                    paymentState = paymentStatus?.State ?? payment?.State,
                    createdAt = DateTime.UtcNow
                };

                var logFile = await _paymentService.LogTransactionAsync(
                    transactionLog);

                return Ok(new
                {
                    message = "Payment workflow completed.",
                    transaction = transactionLog,
                    paymentStatus = paymentStatus ?? new CloverPaymentStatusResponse
                    {
                        Id = payment?.Id ?? string.Empty,
                        Result = payment?.Result ?? string.Empty,
                        State = payment?.State ?? string.Empty,
                        Amount = amountInCents
                    },
                    logFile = logFile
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

        [HttpGet("status/{paymentId}")]
        public async Task<IActionResult> GetPaymentStatus(
            string paymentId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                return BadRequest(new
                {
                    error = "Payment ID is required."
                });
            }

            try
            {
                var paymentStatus =
                    await _paymentService.GetPaymentStatusAsync(
                        paymentId,
                        cancellationToken);

                if (paymentStatus == null)
                {
                    return NotFound(new
                    {
                        error = "Payment not found."
                    });
                }

                return Ok(new
                {
                    message = "Payment status fetched successfully.",
                    paymentStatus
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
