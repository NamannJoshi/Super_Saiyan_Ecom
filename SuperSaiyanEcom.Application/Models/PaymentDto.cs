namespace SuperSaiyanEcom.Application.Models;

public class PaymentDto
{
}

public class PaymentRequestDto
{
  // Only the order id is accepted; amount and payment id are decided server-side.
  public Guid OrderId { get; set; }
}
