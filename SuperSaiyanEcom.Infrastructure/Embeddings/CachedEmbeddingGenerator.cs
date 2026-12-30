using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Hybrid;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Embeddings;

// Caches search-query vectors in front of Gemini. The same text and model always give the same vector,
// so entries are never evicted; the TTL only drops searches nobody repeats. Failures throw and are
// therefore not cached. Product (Document) embeddings are stored in the database and pass through.
public class CachedEmbeddingGenerator : IEmbeddingGenerator
{
  private static readonly HybridCacheEntryOptions Options = new() { Expiration = TimeSpan.FromHours(24) };

  private readonly GeminiEmbeddingGenerator inner;
  private readonly HybridCache cache;
  private readonly EmbeddingSettings settings;

  public CachedEmbeddingGenerator(GeminiEmbeddingGenerator inner, HybridCache cache, EmbeddingSettings settings)
  {
    this.inner = inner;
    this.cache = cache;
    this.settings = settings;
  }

  public async Task<IReadOnlyList<float[]>> Embed(IReadOnlyList<string> inputs, EmbeddingPurpose purpose, CancellationToken cancellationToken = default)
  {
    if (purpose != EmbeddingPurpose.Query)
      return await this.inner.Embed(inputs, purpose, cancellationToken);

    var vectors = new List<float[]>(inputs.Count);
    foreach (var input in inputs)
      vectors.Add(await this.EmbedQuery(Normalize(input), cancellationToken));

    return vectors;
  }

  private async Task<float[]> EmbedQuery(string query, CancellationToken cancellationToken)
  {
    var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(query)));

    // Raw bytes (6 KB) rather than float[], which would be cached as JSON at about three times the size.
    var bytes = await this.cache.GetOrCreateAsync(
      $"emb:{this.settings.Model}:{EmbeddingSettings.Dimensions}:{hash}",
      async token =>
      {
        var vectors = await this.inner.Embed(new[] { query }, EmbeddingPurpose.Query, token);
        return MemoryMarshal.AsBytes(vectors[0].AsSpan()).ToArray();
      },
      Options,
      cancellationToken: cancellationToken);

    return MemoryMarshal.Cast<byte, float>(bytes).ToArray();
  }

  // "Red Shoes" and "red  shoes" share one entry.
  private static string Normalize(string query) =>
    string.Join(' ', query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}
