namespace BasicPaymentWorkflow.Models;

public class CreateOrderRequest
{
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
