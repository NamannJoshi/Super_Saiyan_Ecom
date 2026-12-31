namespace SuperSaiyanEcom.Application.Models;

public class PaymentDto
{
}

public class CheckoutSessionDto
{
  public Guid OrderId { get; set; }
}

public class PaymentRequestDto
{
  // Only the order id is accepted; amount and payment id are decided server-side.
  public Guid OrderId { get; set; }
}
