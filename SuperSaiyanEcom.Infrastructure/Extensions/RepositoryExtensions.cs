using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Infrastructure.Repositories;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class RepositoryExtensions
{
  public static IServiceCollection AddRepositories(this IServiceCollection services)
  {
    services.AddScoped<IProductRepository, ProductRepository>();
    services.AddScoped<IRepository<Product>>(sp => sp.GetRequiredService<IProductRepository>());
    services.AddScoped<IRepository<ProductCategory>, ProductCategoryRepository>();
    services.AddScoped<IRepository<Review>, ReviewRepository>();
    services.AddScoped<ICartRepository, CartRepository>();
    services.AddScoped<IOrderRepository, OrderRepository>();
    services.AddScoped<IPaymentRepository, PaymentRepository>();
    services.AddScoped<IReservationRepository, ReservationRepository>();
    services.AddScoped<IShippingAddressRepository, ShippingAddressRepository>();
    services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
    services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
    services.AddScoped<IOutboxEmailRepository, OutboxEmailRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    services.AddScoped<IUserRepository, UserRepository>();
    services.AddScoped<IRepository<User>>(sp => sp.GetRequiredService<IUserRepository>());
    return services;
  }
}
