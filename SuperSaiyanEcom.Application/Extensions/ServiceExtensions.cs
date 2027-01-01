using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Application.Services.Implementations;

namespace SuperSaiyanEcom.Application.Extensions;

public static class ServiceExtensions
{
  public static IServiceCollection AddApplicationServices(this IServiceCollection services)
  {
    services.AddScoped<IProductService, ProductService>();
    services.AddScoped<IProductEmbeddingService, ProductEmbeddingService>();
    services.AddScoped<IProductCategoryService, ProductCategoryService>();
    services.AddScoped<IReviewService, ReviewService>();
    services.AddScoped<IUserService, UserService>();
    services.AddScoped<IAuthService, AuthService>();
    services.AddScoped<ICartService, CartService>();
    services.AddScoped<IOrderService, OrderService>();
    services.AddScoped<IPaymentService, PaymentService>();
    services.AddScoped<OrderEventQueue>();
    services.AddScoped<IOrderNotifier, OrderNotifier>();
    services.AddScoped<IEmailOutboxService, EmailOutboxService>();
    services.AddScoped<IExpirySweeperService, ExpirySweeperService>();
    services.AddScoped<IShippingAddressService, ShippingAddressService>();

    return services;
  }
}
