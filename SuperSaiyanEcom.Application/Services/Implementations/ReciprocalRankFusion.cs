namespace SuperSaiyanEcom.Application.Services.Implementations;

// Reciprocal Rank Fusion: score(d) = sum over rankings of 1 / (k + rank(d)), rank starting at 1.
// Uses ranks only, so the incomparable scores (ts_rank vs cosine distance) never need normalising.
public static class ReciprocalRankFusion
{
  // 60 is the constant from the original RRF paper; larger k flattens the advantage of top ranks.
  public const int DefaultK = 60;

  // Returns the ids of both rankings merged, best first.
  public static List<Guid> Fuse(IReadOnlyList<Guid> textRanking, IReadOnlyList<Guid> semanticRanking, int k = DefaultK)
  {
    var scores = new Dictionary<Guid, double>();

    foreach (var ranking in new[] { textRanking, semanticRanking })
      for (var i = 0; i < ranking.Count; i++)
        scores[ranking[i]] = scores.GetValueOrDefault(ranking[i]) + 1.0 / (k + i + 1);

    // Ties (same score) break on Id so the order is deterministic.
    return scores
      .OrderByDescending(s => s.Value).ThenBy(s => s.Key)
      .Select(s => s.Key)
      .ToList();
  }
}
