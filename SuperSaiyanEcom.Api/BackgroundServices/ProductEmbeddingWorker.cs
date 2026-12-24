using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.BackgroundServices;

// Keeps products.Embedding filled: embeds new products, products whose text was edited (their
// embedding is cleared on update) and anything that existed before semantic search was enabled.
public class ProductEmbeddingWorker : BackgroundService
{
  private readonly IServiceScopeFactory scopeFactory;
  private readonly EmbeddingSettings settings;
  private readonly ILogger<ProductEmbeddingWorker> logger;

  public ProductEmbeddingWorker(
    IServiceScopeFactory scopeFactory,
    EmbeddingSettings settings,
    ILogger<ProductEmbeddingWorker> logger)
  {
    this.scopeFactory = scopeFactory;
    this.settings = settings;
    this.logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (!this.settings.Enabled)
    {
      this.logger.LogInformation("Product embeddings are disabled; search is text-only.");
      return;
    }

    using var timer = new PeriodicTimer(this.settings.BackfillInterval);

    do
    {
      try
      {
        // Drain the backlog in batches; a failed batch stops this tick and is retried on the next.
        while (!stoppingToken.IsCancellationRequested)
        {
          await using var scope = this.scopeFactory.CreateAsyncScope();
          var embedder = scope.ServiceProvider.GetRequiredService<IProductEmbeddingService>();

          var stored = await embedder.EmbedMissing(this.settings.BackfillBatchSize, stoppingToken);
          if (stored == 0) break;

          this.logger.LogInformation("Embedded {Count} product(s).", stored);
        }
      }
      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception ex)
      {
        this.logger.LogError(ex, "Product embedding run failed.");
      }
    }
    while (await WaitNext(timer, stoppingToken));
  }

  private static async Task<bool> WaitNext(PeriodicTimer timer, CancellationToken cancellationToken)
  {
    try { return await timer.WaitForNextTickAsync(cancellationToken); }
    catch (OperationCanceledException) { return false; }
  }
}
