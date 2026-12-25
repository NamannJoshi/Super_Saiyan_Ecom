using System.Buffers.Text;
using System.Text.Json;

namespace SuperSaiyanEcom.Application.Models;

// Page/pageSize paging (orders, cart). Out-of-range values are clamped, not rejected.
public class PageRequest
{
  public const int MaxPageSize = 50;
  private const int MaxPage = 100_000;

  private int page = 1;
  private int pageSize = 20;

  public int Page
  {
    get => this.page;
    set => this.page = Math.Clamp(value, 1, MaxPage);
  }

  public int PageSize
  {
    get => this.pageSize;
    set => this.pageSize = Math.Clamp(value, 1, MaxPageSize);
  }
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
  public int TotalPages => (int)Math.Ceiling(this.TotalCount / (double)this.PageSize);

  public PagedResult<TOut> Map<TOut>(Func<T, TOut> selector) =>
    new(this.Items.Select(selector).ToList(), this.Page, this.PageSize, this.TotalCount);
}

// Cursor (keyset) paging for infinite scroll. NextCursor is null on the last page.
public record CursorResult<T>(IReadOnlyList<T> Items, string? NextCursor);

// Where the next page starts. Opaque to clients (base64url JSON).
// Browse mode (Search null): keyset on (CreatedAt desc, Id desc) -> CreatedAtTicks + Id of the last product.
// Search mode: a fused ranking has no stable key to resume from, so it pages by Offset into the
// ranking. Search is stored so a cursor can't be replayed against a different query.
public sealed record ProductCursor(string? Search, int? Offset, long? CreatedAtTicks, Guid? Id)
{
  public string Encode() => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(this));

  public static ProductCursor Decode(string cursor)
  {
    try
    {
      return JsonSerializer.Deserialize<ProductCursor>(Base64Url.DecodeFromChars(cursor))
        ?? throw new ArgumentException("Invalid cursor.");
    }
    catch (Exception ex) when (ex is FormatException or JsonException)
    {
      throw new ArgumentException("Invalid cursor.");
    }
  }
}
