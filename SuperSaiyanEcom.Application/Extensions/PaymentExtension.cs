using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.Options;

namespace SuperSaiyanEcom.Application.Extensions;

public static class PaymentExtension
{
  public static IServiceCollection AddPaymentDeps(this IServiceCollection services)
  {
    services.AddOptions<StripeOptions>()
      .BindConfiguration(StripeOptions.SectionName)
      .ValidateOnStart();

    return services;
  }
}
