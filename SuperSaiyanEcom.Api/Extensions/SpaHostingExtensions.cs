using Microsoft.Net.Http.Headers;

namespace SuperSaiyanEcom.Api.Extensions;

// In production the Angular build (SuperSaiyanEcom.Web) is copied into wwwroot and served by this
// app, so the SPA and the API share one origin: no CORS, and the SameSite=Strict auth cookies work.
// In development wwwroot is empty and the Angular dev server proxies /api here instead.
public static class SpaHostingExtensions
{
  // Registered through DI so UseStaticFiles and MapFallbackToFile (deep links) share one cache policy.
  public static IServiceCollection AddSpaHosting(this IServiceCollection services)
  {
    services.Configure<StaticFileOptions>(options => options.OnPrepareResponse = context =>
    {
      var headers = context.Context.Response.Headers;
      var name = context.File.Name;

      // index.html names the current hashed bundles, so it must always be revalidated (or a
      // browser keeps loading bundles that no longer exist after a deploy); the bundles
      // themselves never change under the same name.
      if (name.Equals("index.html", StringComparison.OrdinalIgnoreCase))
        headers[HeaderNames.CacheControl] = "no-cache";
      else if (name.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".css", StringComparison.OrdinalIgnoreCase))
        headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
    });
    return services;
  }

  public static IApplicationBuilder UseSpaStaticFiles(this IApplicationBuilder app)
  {
    // "/" -> index.html (the fallback route below doesn't match an empty path).
    app.UseDefaultFiles();
    return app.UseStaticFiles();
  }

  // Client-side routes (/products/42, /admin/orders) all load index.html. Unknown /api paths must
  // still 404 as JSON rather than return the app's HTML. `nonfile` leaves paths with an extension
  // (bundles, favicon) to the static-file middleware: routing runs first, and static files are
  // skipped for any request that already matched an endpoint.
  public static IEndpointRouteBuilder MapSpaFallback(this IEndpointRouteBuilder endpoints)
  {
    endpoints.MapFallbackToFile("{*path:nonfile:regex(^(?!api/).*$)}", "index.html");
    return endpoints;
  }
}
