using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IPaymentService
{
  // Starts a payment attempt for the caller's own Pending order and returns the Stripe Checkout URL.
  // Throws NotFoundException if the order isn't the caller's.
  Task<string> RedirectToPaymentGateway(Guid orderId, Guid userId);
  // The caller's order behind a Stripe Checkout Session. Read-only: only the webhook confirms orders.
  // Throws NotFoundException if the session is unknown or the order isn't the caller's.
  Task<CheckoutSessionDto> GetCheckoutSession(string checkoutSessionId, Guid userId, CancellationToken cancellationToken);
  // Verifies the Stripe signature, then records the payment result and confirms the order
  // in one transaction. Throws if the signature is invalid or processing fails (Stripe retries).
  Task HandleStripeWebhook(string json, string signature, CancellationToken cancellationToken);
  Task Create(PaymentDto payload);
}
