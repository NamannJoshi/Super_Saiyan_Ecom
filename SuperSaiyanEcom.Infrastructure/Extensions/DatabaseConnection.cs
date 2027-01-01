using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pgvector.EntityFrameworkCore;
using SuperSaiyanEcom.Infrastructure.Caching;
using SuperSaiyanEcom.Infrastructure.Realtime;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class DatabaseConnection
{
  public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
  {
    var useDirect = bool.TryParse(config["UseDirectDatabaseConnection"], out var direct) && direct;

    var connectionName = useDirect
        ? "DatabaseUrlDirect"
        : "DatabaseUrlPooled";

    var connString = config.GetConnectionString(connectionName)
      ?? throw new InvalidOperationException(
        $"Connection string '{connectionName}' is not configured. " +
        $"Set it with: dotnet user-secrets set \"ConnectionStrings:{connectionName}\" \"<connection string>\" " +
        $"(or the ConnectionStrings__{connectionName} environment variable).");

    services.AddScoped<OrderEventInterceptor>();
    services.AddDbContext<AppDbContext>((sp, options) => options
      .UseNpgsql(connString, npgsql => npgsql.UseVector())
      .AddInterceptors(
        sp.GetRequiredService<CacheEvictionInterceptor>(),
        sp.GetRequiredService<OrderEventInterceptor>()));
    return services;
  }
}
