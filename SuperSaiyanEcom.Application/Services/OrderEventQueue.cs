namespace SuperSaiyanEcom.Application.Services;

/// <summary>
/// Order events raised by the current scope and not yet committed. Infrastructure's OrderEventInterceptor
/// broadcasts them after the commit, so a browser never re-reads an order before its change is visible.
/// </summary>
public class OrderEventQueue
{
  private readonly List<OrderEvent> pending = new();

  public void Add(OrderEvent orderEvent) => this.pending.Add(orderEvent);

  public void Clear() => this.pending.Clear();

  public IReadOnlyList<OrderEvent> TakeAll()
  {
    var events = this.pending.ToList();
    this.pending.Clear();
    return events;
  }
}
