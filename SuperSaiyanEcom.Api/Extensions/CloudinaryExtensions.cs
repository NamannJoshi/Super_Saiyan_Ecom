using SuperSaiyanEcom.Application.Options;

namespace SuperSaiyanEcom.Api.Extensions;

public static class CloudinaryExtensions
{
  public static IServiceCollection AddCloudinary(this IServiceCollection services, IConfiguration config)
  {
    var settings = config.GetSection(CloudinarySettings.SectionName).Get<CloudinarySettings>() ?? new CloudinarySettings();
    services.AddSingleton(settings);
    return services;
  }
}
