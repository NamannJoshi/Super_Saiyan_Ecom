using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.Options;

namespace SuperSaiyanEcom.Application.Extensions;

public static class PaymentExtension
{
  public static IServiceCollection AddPaymentDeps(this IServiceCollection services)
  {
    services.AddOptions<StripeOptions>()
      .BindConfiguration(StripeOptions.SectionName)
      .Validate(
        o => IsAbsoluteUrl(o.SuccessUrl) && o.SuccessUrl.Contains("{CHECKOUT_SESSION_ID}"),
        "Stripe:SuccessUrl must be an absolute URL containing {CHECKOUT_SESSION_ID} " +
        "(env var Stripe__SuccessUrl).")
      .Validate(
        o => IsAbsoluteUrl(o.CancelUrl),
        "Stripe:CancelUrl must be an absolute URL (env var Stripe__CancelUrl).")
      .Validate(
        o => !string.IsNullOrWhiteSpace(o.Currency),
        "Stripe:Currency must be set (e.g. inr).")
      .ValidateOnStart();

    return services;
  }

  private static bool IsAbsoluteUrl(string value) =>
    Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
}
