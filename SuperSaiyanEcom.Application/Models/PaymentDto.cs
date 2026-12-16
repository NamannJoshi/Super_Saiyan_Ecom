namespace SuperSaiyanEcom.Application.Models;

public class PaymentDto
{
}

public class PaymentRequestDto
{
  public decimal TotalAmount { get; set; }
  public Guid OrderId { get; set; }
  public Guid PaymentId { get; set; }
}
