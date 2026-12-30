namespace SuperSaiyanEcom.Application.Options;

/// <summary>
/// Google Gemini embedding API. Disabled by default: search then falls back to text-only.
/// Put the key in user-secrets ("Embeddings:ApiKey"), never in appsettings.
/// </summary>
public class EmbeddingSettings
{
  public const string SectionName = "Embeddings";

  // The products.Embedding column is vector(1536). Changing this needs a migration + re-embed.
  public const int Dimensions = 1536;

  public bool Enabled { get; set; } = false;
  public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";
  public string ApiKey { get; set; } = string.Empty;
  // gemini-embedding-001 supports 128-3072 dimensions; we request 1536 to match the column.
  public string Model { get; set; } = "gemini-embedding-001";

  // Semantic hits farther than this cosine distance (0 = identical, 2 = opposite) are dropped,
  // otherwise nearest-neighbour search would always return something, however unrelated.
  public double MaxCosineDistance { get; set; } = 0.65;

  // Cutoff for a product's "similar products". Stricter than search: two product texts sit closer
  // together than a short query and a product text. A starting estimate; tune it on the real catalogue.
  public double MaxSimilarProductDistance { get; set; } = 0.35;

  // Subtracted from the distance of products in the same category when ranking similar products, so
  // they win close calls without shutting out clearly better matches elsewhere. 0 turns it off.
  public double SameCategoryBoost { get; set; } = 0.05;

  // Background worker that embeds new/changed products.
  public TimeSpan BackfillInterval { get; set; } = TimeSpan.FromSeconds(30);
  public int BackfillBatchSize { get; set; } = 32;
}
