using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace SuperSaiyanEcom.Api.Extensions;

/// <summary>
/// Behind a reverse proxy (most hosts) the TCP peer is the proxy, so without this every user
/// would share one rate-limit bucket. Headers are only honoured from trusted proxies, otherwise
/// anyone could send a fake X-Forwarded-For and dodge the limits.
/// </summary>
public class ForwardedHeadersSettings
{
  public const string SectionName = "ForwardedHeaders";

  /// <summary>Turn on when the API runs behind a proxy/load balancer.</summary>
  public bool Enabled { get; set; }

  /// <summary>
  /// Trust any proxy. Only safe when the app is reachable ONLY through the host's proxy
  /// (typical for PaaS/container platforms). Otherwise list <see cref="KnownProxies"/> / <see cref="KnownNetworks"/>.
  /// </summary>
  public bool TrustAllProxies { get; set; }

  public string[] KnownProxies { get; set; } = [];

  /// <summary>CIDR ranges such as 10.0.0.0/8.</summary>
  public string[] KnownNetworks { get; set; } = [];
}

public static class ForwardedHeadersExtensions
{
  public static IServiceCollection AddAppForwardedHeaders(this IServiceCollection services, IConfiguration config)
  {
    var settings = config.GetSection(ForwardedHeadersSettings.SectionName).Get<ForwardedHeadersSettings>() ?? new ForwardedHeadersSettings();
    services.AddSingleton(settings);

    if (!settings.Enabled) return services;

    services.Configure<ForwardedHeadersOptions>(options =>
    {
      options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
      options.ForwardLimit = 1;

      if (settings.TrustAllProxies)
      {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        return;
      }

      foreach (var proxy in settings.KnownProxies)
        options.KnownProxies.Add(IPAddress.Parse(proxy));

      foreach (var network in settings.KnownNetworks)
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    });

    return services;
  }
}
