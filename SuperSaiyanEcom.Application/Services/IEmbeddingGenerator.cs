namespace SuperSaiyanEcom.Application.Services;

// Retrieval models embed what is searched for differently from what is searched in.
public enum EmbeddingPurpose { Document, Query }

public interface IEmbeddingGenerator
{
  // One vector per input, same order. Each has EmbeddingSettings.Dimensions floats.
  Task<IReadOnlyList<float[]>> Embed(IReadOnlyList<string> inputs, EmbeddingPurpose purpose, CancellationToken cancellationToken = default);
}
