using System.Dynamic;
using System.Security.Cryptography;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Domain.Entities;

public class Payment: AuditableEntity
{
  private Payment() {}
  internal Payment(string paymentMethod, decimal amount)
  {
    this.PaymentMethod = paymentMethod;
    this.Amount = amount;
    this.ExpiresAt = DateTime.UtcNow.AddMinutes(10);
  }

  public Guid OrderId { get; set; }
  public string PaymentProviderId { get; set; }
  public Order Order { get; set; }
  public decimal Amount { get; set; }
  public PaymentStatus Status { get; set; }
  public DateTime ExpiresAt { get; set; }
  public string PaymentMethod { get; set; } = "Stripe";
}
