using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Infrastructure.Repositories;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class RepositoryExtensions
{
  public static IServiceCollection AddRepositories(this IServiceCollection services)
  {
    services.AddScoped<IRepository<Product>, ProductRepository>();
    services.AddScoped<IRepository<ProductCategory>, ProductCategoryRepository>();
    services.AddScoped<IRepository<Review>, ReviewRepository>();
    services.AddScoped<IRepository<User>, UserRepository>();
    return services;
  }
}
