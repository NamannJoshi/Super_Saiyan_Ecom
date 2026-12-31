using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Infrastructure.Email;
using SuperSaiyanEcom.Infrastructure.Security;

namespace SuperSaiyanEcom.Api.Extensions;

public static class AuthExtensions
{
  public static IServiceCollection AddEmailAndPasswordReset(this IServiceCollection services, IConfiguration config, IHostEnvironment env)
  {
    var email = config.GetSection(EmailSettings.SectionName).Get<EmailSettings>() ?? new EmailSettings();
    var reset = config.GetSection(PasswordResetSettings.SectionName).Get<PasswordResetSettings>() ?? new PasswordResetSettings();

    // The reset email links here. The appsettings default is a localhost URL, which is only right in development.
    if (!env.IsDevelopment()
        && (!Uri.TryCreate(reset.FrontendResetUrl, UriKind.Absolute, out var resetUri) || resetUri.IsLoopback))
      throw new InvalidOperationException(
        "PasswordReset:FrontendResetUrl must be the public URL of your frontend's reset page, not localhost. " +
        "Set the PasswordReset__FrontendResetUrl environment variable.");

    // A failed send is only logged, never shown to the user, so catch missing settings at startup.
    if (!env.IsDevelopment())
      EnsureEmailConfigured(email);

    services.AddSingleton(email);
    services.AddSingleton(reset);

    if (email.Provider == EmailProvider.Mailtrap)
      services.AddHttpClient<IEmailSender, MailtrapEmailSender>(client =>
      {
        client.BaseAddress = new Uri(email.ApiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", email.ApiToken);
      });
    else
      services.AddSingleton<IEmailSender, SmtpEmailSender>();

    return services;
  }

  private static void EnsureEmailConfigured(EmailSettings email)
  {
    var missing = new List<string>();
    if (string.IsNullOrWhiteSpace(email.FromAddress)) missing.Add("Email__FromAddress");
    if (email.Provider == EmailProvider.Mailtrap && string.IsNullOrWhiteSpace(email.ApiToken)) missing.Add("Email__ApiToken");
    if (email.Provider == EmailProvider.Smtp && string.IsNullOrWhiteSpace(email.Host)) missing.Add("Email__Host");

    if (missing.Count > 0)
      throw new InvalidOperationException(
        $"Email is not configured for provider {email.Provider}. Set the environment variable(s): {string.Join(", ", missing)}.");
  }

  public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
  {
    var settings = config.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();

    if (settings.SigningKey.Length < 32)
      throw new InvalidOperationException(
        "Jwt:SigningKey is missing or shorter than 32 characters. " +
        "Set it with: dotnet user-secrets set \"Jwt:SigningKey\" \"<long random string>\" " +
        "(or the Jwt__SigningKey environment variable).");

    services.AddSingleton(settings);
    services.AddSingleton<IJwtTokenService, JwtTokenService>();

    services
      .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
      .AddJwtBearer(options =>
      {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
          ValidateIssuer = true,
          ValidIssuer = settings.Issuer,
          ValidateAudience = true,
          ValidAudience = settings.Audience,
          ValidateIssuerSigningKey = true,
          IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
          ValidateLifetime = true,
          ClockSkew = TimeSpan.FromSeconds(30),
          NameClaimType = "name",
          RoleClaimType = "role",
        };

        // The browser app sends the access token as an HttpOnly cookie; an explicit Authorization
        // header (Swagger, scripts) still wins when present.
        options.Events = new JwtBearerEvents
        {
          OnMessageReceived = context =>
          {
            if (string.IsNullOrEmpty(context.Request.Headers.Authorization)
                && context.Request.Cookies.TryGetValue(settings.AccessCookieName, out var cookie)
                && !string.IsNullOrEmpty(cookie))
              context.Token = cookie;

            return Task.CompletedTask;
          },
        };
      });

    services.AddAuthorization();
    return services;
  }
}
