using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services;

public enum OrderEventKind
{
  StatusChanged,
  /// <summary>A payment succeeded but its order couldn't be confirmed (cancelled, or already paid).</summary>
  PaymentNeedsReview,
}

public record OrderEvent(OrderEventKind Kind, Guid OrderId, Guid UserId, string OrderNumber, OrderStatus Status);

/// <summary>Pushes order events to connected browsers. Best effort: whoever is offline misses them.</summary>
public interface IOrderBroadcaster
{
  Task Broadcast(OrderEvent orderEvent, CancellationToken cancellationToken = default);
}
