namespace SuperSaiyanEcom.Application.Options;

public class StripeOptions
{
  public const string SectionName = "Stripe";
  public string PublishableKey { get; set; }
  public string SecretKey { get; set; }
  public string WebhookSecret { get; set; }

  // Where Stripe sends the customer after paying / cancelling: frontend pages, absolute URLs.
  // SuccessUrl must contain the literal {CHECKOUT_SESSION_ID}; Stripe substitutes it.
  public string SuccessUrl { get; set; } = string.Empty;
  public string CancelUrl { get; set; } = string.Empty;

  // ISO 4217 code, lowercase. Amounts are sent as value * 100, so use a 2-decimal currency.
  public string Currency { get; set; } = "inr";
}
