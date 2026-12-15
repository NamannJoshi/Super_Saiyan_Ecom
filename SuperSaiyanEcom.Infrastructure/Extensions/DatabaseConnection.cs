using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class DatabaseConnection
{
  public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
  {
    var useDirect = bool.TryParse(config["UseDirectDatabaseConnection"], out var direct) && direct;

    var connectionName = useDirect
        ? "DatabaseUrlDirect"
        : "DatabaseUrlPooled";

    var connString = config.GetConnectionString(connectionName);

    services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connString));
    return services;
  }
}
