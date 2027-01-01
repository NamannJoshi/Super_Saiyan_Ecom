using System.Text.Json.Serialization;
using Microsoft.OpenApi;
using SuperSaiyanEcom.Api.BackgroundServices;
using SuperSaiyanEcom.Api.ExceptionHandling;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Extensions;
using SuperSaiyanEcom.Application.MappingProfiles;
using SuperSaiyanEcom.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Add services to the container.
builder.Services.AddCaching(config);
builder.Services.AddDatabase(config);
builder.Services.AddRepositories();
builder.Services.AddCloudinary(config);
builder.Services.AddApplicationServices();
builder.Services.AddEmbeddings(config);
builder.Services.AddPaymentDeps();
builder.Services.AddJwtAuthentication(config);
builder.Services.AddEmailAndPasswordReset(config, builder.Environment);
builder.Services.AddAppForwardedHeaders(config);
builder.Services.AddAppRateLimiting(config);
builder.Services.AddSpaHosting();
builder.Services.AddRealtime();

// Small bodies only: every endpoint takes tiny JSON, including the unauthenticated Stripe webhook.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1 * 1024 * 1024);
builder.Services.Configure<ExpirySweeperOptions>(config.GetSection(ExpirySweeperOptions.SectionName));
builder.Services.AddHostedService<ExpirySweeperWorker>();
builder.Services.Configure<EmailOutboxOptions>(config.GetSection(EmailOutboxOptions.SectionName));
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddHostedService<ProductEmbeddingWorker>();
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(ProductProfile).Assembly));

// Enums go over the wire by name ("Admin", "Pending"), not by number.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Usually not needed: calling /api/auth/login here sets the access_token cookie, which every later call sends. " +
                      "Paste a JWT (no 'Bearer ' prefix) only to act as a different user than the cookie's.",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>(),
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
// Must run before anything that reads the client IP (rate limiting, HTTPS redirection).
if (app.Services.GetRequiredService<ForwardedHeadersSettings>().Enabled)
    app.UseForwardedHeaders();

app.UseExceptionHandler();   // wraps everything below
app.UseStatusCodePages();    // bare 401/403/404 responses also come back as problem+json

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    // "Try it out" must pass the CSRF header check like the SPA does.
    app.UseSwaggerUI(options => options.UseRequestInterceptor(
        $"(req) => {{ req.headers['{CsrfExtensions.HeaderName}'] = '{CsrfExtensions.HeaderValue}'; return req; }}"));
}

app.UseHttpsRedirection();
app.UseSpaStaticFiles();     // the Angular build in wwwroot (production image); before auth and rate limits
app.UseAuthentication();
app.UseCsrfHeaderCheck();
app.UseRateLimiter();        // after authentication so limits can be keyed by user id
app.UseAuthorization();
app.MapControllers();
app.MapRealtime();
app.MapSpaFallback();
app.Run();
