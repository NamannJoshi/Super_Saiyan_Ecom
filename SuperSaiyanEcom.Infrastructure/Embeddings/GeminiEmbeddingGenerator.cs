using System.Net.Http.Json;
using System.Text.Json.Serialization;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Embeddings;

// Gemini API: POST {BaseUrl}/models/{model}:batchEmbedContents (max 100 inputs per call).
public class GeminiEmbeddingGenerator : IEmbeddingGenerator
{
  private const int MaxBatch = 100;

  private readonly HttpClient http;
  private readonly EmbeddingSettings settings;

  public GeminiEmbeddingGenerator(HttpClient http, EmbeddingSettings settings)
  {
    this.http = http;
    this.settings = settings;
  }

  public async Task<IReadOnlyList<float[]>> Embed(IReadOnlyList<string> inputs, EmbeddingPurpose purpose, CancellationToken cancellationToken = default)
  {
    var result = new List<float[]>(inputs.Count);

    foreach (var chunk in inputs.Chunk(MaxBatch))
      result.AddRange(await this.EmbedBatch(chunk, purpose, cancellationToken));

    return result;
  }

  private async Task<List<float[]>> EmbedBatch(string[] inputs, EmbeddingPurpose purpose, CancellationToken cancellationToken)
  {
    var model = $"models/{this.settings.Model}";
    var taskType = purpose == EmbeddingPurpose.Query ? "RETRIEVAL_QUERY" : "RETRIEVAL_DOCUMENT";

    var request = new BatchRequest(inputs.Select(text => new EmbedRequest(
      model,
      new Content(new[] { new Part(text) }),
      taskType,
      EmbeddingSettings.Dimensions)).ToList());

    using var response = await this.http.PostAsJsonAsync($"{model}:batchEmbedContents", request, cancellationToken);
    response.EnsureSuccessStatusCode();

    var body = await response.Content.ReadFromJsonAsync<BatchResponse>(cancellationToken)
      ?? throw new InvalidOperationException("Empty response from the embedding provider.");

    if (body.Embeddings.Count != inputs.Length)
      throw new InvalidOperationException($"Gemini returned {body.Embeddings.Count} embeddings for {inputs.Length} inputs.");

    return body.Embeddings.Select(e =>
    {
      if (e.Values.Length != EmbeddingSettings.Dimensions)
        throw new InvalidOperationException(
          $"Embedding model '{this.settings.Model}' returned {e.Values.Length} dimensions, expected {EmbeddingSettings.Dimensions}.");
      return Normalize(e.Values);
    }).ToList();
  }

  // Gemini only returns unit-length vectors at its full 3072 dimensions; shorter ones need normalising.
  private static float[] Normalize(float[] v)
  {
    var norm = MathF.Sqrt(v.Sum(x => x * x));
    if (norm == 0f) return v;
    for (var i = 0; i < v.Length; i++) v[i] /= norm;
    return v;
  }

  private sealed record BatchRequest([property: JsonPropertyName("requests")] List<EmbedRequest> Requests);

  private sealed record EmbedRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("content")] Content Content,
    [property: JsonPropertyName("taskType")] string TaskType,
    [property: JsonPropertyName("outputDimensionality")] int OutputDimensionality);

  private sealed record Content([property: JsonPropertyName("parts")] Part[] Parts);

  private sealed record Part([property: JsonPropertyName("text")] string Text);

  private sealed record BatchResponse([property: JsonPropertyName("embeddings")] List<Item> Embeddings);

  private sealed record Item([property: JsonPropertyName("values")] float[] Values);
}
