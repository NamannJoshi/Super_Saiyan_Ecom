using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using SuperSaiyanEcom.Api.Realtime;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Extensions;

// Connections live in this process's memory. Running more than one instance needs a backplane
// (Microsoft.AspNetCore.SignalR.StackExchangeRedis) so an event reaches browsers on the others.
public static class RealtimeExtensions
{
  // Must stay under /api: the access-token cookie is only sent there.
  private const string OrderHubPath = "/api/hubs/orders";

  public static IServiceCollection AddRealtime(this IServiceCollection services)
  {
    services.AddSignalR()
      .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
    services.AddSingleton<IOrderBroadcaster, SignalROrderBroadcaster>();
    return services;
  }

  public static IEndpointRouteBuilder MapRealtime(this IEndpointRouteBuilder endpoints)
  {
    // A connection ends with its access token; the client renews the cookie and reconnects.
    endpoints.MapHub<OrderHub>(OrderHubPath, options => options.CloseOnAuthenticationExpiration = true);
    return endpoints;
  }
}
