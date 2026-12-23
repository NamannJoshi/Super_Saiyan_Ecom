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
builder.Services.AddDatabase(config);
builder.Services.AddRepositories();
builder.Services.AddApplicationServices();
builder.Services.AddPaymentDeps();
builder.Services.AddJwtAuthentication(config);
builder.Services.AddEmailAndPasswordReset(config);
builder.Services.AddAppRateLimiting();
builder.Services.Configure<ExpirySweeperOptions>(config.GetSection(ExpirySweeperOptions.SectionName));
builder.Services.AddHostedService<ExpirySweeperWorker>();
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(ProductProfile).Assembly));

builder.Services.AddControllers();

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
        Description = "Paste the token returned by /api/auth/login (no 'Bearer ' prefix).",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>(),
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();   // must stay first so it wraps everything below
app.UseStatusCodePages();    // bare 401/403/404 responses also come back as problem+json

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
