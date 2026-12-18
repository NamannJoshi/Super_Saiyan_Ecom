using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IPaymentService
{
  Task<string> RedirectToPaymentGateway(PaymentRequestDto dto);
  // Verifies the Stripe signature, then records the payment result and confirms the order
  // in one transaction. Throws if the signature is invalid or processing fails (Stripe retries).
  Task HandleStripeWebhook(string json, string signature, CancellationToken cancellationToken);
  Task Create(PaymentDto payload);
}
