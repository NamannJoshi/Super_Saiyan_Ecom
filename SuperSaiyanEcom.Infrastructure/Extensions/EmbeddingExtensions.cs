using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Infrastructure.Embeddings;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class EmbeddingExtensions
{
  public static IServiceCollection AddEmbeddings(this IServiceCollection services, IConfiguration config)
  {
    var settings = config.GetSection(EmbeddingSettings.SectionName).Get<EmbeddingSettings>() ?? new EmbeddingSettings();
    services.AddSingleton(settings);

    services.AddHttpClient<GeminiEmbeddingGenerator>(client =>
    {
      // Trailing slash so the relative "models/..." path is appended rather than replacing the last segment.
      client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
      client.Timeout = TimeSpan.FromSeconds(20);
      // Header rather than ?key= so the key never ends up in logged URLs.
      if (!string.IsNullOrEmpty(settings.ApiKey))
        client.DefaultRequestHeaders.Add("x-goog-api-key", settings.ApiKey);
    });

    services.AddTransient<IEmbeddingGenerator, CachedEmbeddingGenerator>();
    return services;
  }
}
