using Microsoft.AspNetCore.Mvc;

namespace SuperSaiyanEcom.Api.Extensions;

// Auth rides on cookies, which the browser attaches to any request to this site, including ones
// a hostile page triggers. SameSite=Strict already blocks most of that; as a second layer every
// state-changing API call must carry a custom header. A cross-origin page cannot add one without a
// CORS preflight, and this API has no CORS policy, so such a request never gets through.
public static class CsrfExtensions
{
  public const string HeaderName = "X-Requested-With";
  public const string HeaderValue = "XMLHttpRequest";

  // Called by servers, not browsers: they authenticate another way (Stripe signs its webhook).
  private static readonly PathString[] ExemptPaths = [new("/api/payments/webhook")];

  public static IApplicationBuilder UseCsrfHeaderCheck(this IApplicationBuilder app)
  {
    return app.Use(async (context, next) =>
    {
      var request = context.Request;

      var unsafeMethod = !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
        || HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method));

      if (unsafeMethod
          && request.Path.StartsWithSegments("/api")
          && !ExemptPaths.Any(p => request.Path.StartsWithSegments(p))
          && !string.Equals(request.Headers[HeaderName], HeaderValue, StringComparison.OrdinalIgnoreCase))
      {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
          HttpContext = context,
          ProblemDetails = new ProblemDetails
          {
            Status = StatusCodes.Status403Forbidden,
            Title = "Forbidden",
            Detail = $"State-changing requests must send the {HeaderName}: {HeaderValue} header.",
          },
        });
        return;
      }

      await next();
    });
  }
}
