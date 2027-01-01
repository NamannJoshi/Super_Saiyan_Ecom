using Microsoft.AspNetCore.SignalR;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Realtime;

public enum AdminAlertType
{
  NewPaidOrder,
  PaymentNeedsReview,
}

// Mirrored in SuperSaiyanEcom.Web/src/app/core/realtime/live-orders.service.ts.
public record OrderChangedMessage(Guid OrderId, OrderStatus Status);
public record AdminAlertMessage(AdminAlertType Type, Guid OrderId, string OrderNumber);

public class SignalROrderBroadcaster : IOrderBroadcaster
{
  private const string OrderChanged = "orderChanged";
  private const string AdminAlert = "adminAlert";

  private readonly IHubContext<OrderHub> hub;

  public SignalROrderBroadcaster(IHubContext<OrderHub> hub)
  {
    this.hub = hub;
  }

  public async Task Broadcast(OrderEvent orderEvent, CancellationToken cancellationToken = default)
  {
    var admins = this.hub.Clients.Group(OrderHub.AdminsGroup);

    if (orderEvent.Kind == OrderEventKind.StatusChanged)
    {
      var message = new OrderChangedMessage(orderEvent.OrderId, orderEvent.Status);
      // An admin who owns the order gets it twice; clients only re-read, so that is harmless.
      await Task.WhenAll(
        this.hub.Clients.User(orderEvent.UserId.ToString()).SendAsync(OrderChanged, message, cancellationToken),
        admins.SendAsync(OrderChanged, message, cancellationToken));
    }

    AdminAlertType? alert = orderEvent switch
    {
      { Kind: OrderEventKind.PaymentNeedsReview } => AdminAlertType.PaymentNeedsReview,
      { Status: OrderStatus.Processing } => AdminAlertType.NewPaidOrder,
      _ => null,
    };

    if (alert is { } type)
      await admins.SendAsync(AdminAlert, new AdminAlertMessage(type, orderEvent.OrderId, orderEvent.OrderNumber), cancellationToken);
  }
}
