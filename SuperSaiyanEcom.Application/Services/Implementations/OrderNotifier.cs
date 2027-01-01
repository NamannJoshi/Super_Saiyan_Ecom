using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class OrderNotifier : IOrderNotifier
{
  private readonly IOutboxEmailRepository outbox;
  private readonly IUserRepository userRepository;
  private readonly OrderEventQueue events;
  private readonly PasswordResetSettings resetSettings;
  private readonly string currency;

  public OrderNotifier(
    IOutboxEmailRepository outbox,
    IUserRepository userRepository,
    OrderEventQueue events,
    PasswordResetSettings resetSettings,
    IOptions<StripeOptions> stripeOptions)
  {
    this.outbox = outbox;
    this.userRepository = userRepository;
    this.events = events;
    this.resetSettings = resetSettings;
    this.currency = (stripeOptions.Value.Currency ?? string.Empty).ToUpperInvariant();
  }

  public void StatusChanged(Order order, bool paymentExpired = false)
  {
    this.Raise(OrderEventKind.StatusChanged, order);

    (string Subject, string Message)? content = order.Status switch
    {
      OrderStatus.Processing => ("is confirmed", "Thank you! We've received your payment and are preparing your order."),
      OrderStatus.Shipping => ("has shipped", "Good news: your order is on its way."),
      OrderStatus.Delivered => ("was delivered", "Your order has been delivered. We hope you enjoy it!"),
      OrderStatus.Cancelled when paymentExpired => ("was cancelled", "We cancelled your order because the payment wasn't completed in time. You can place it again whenever you like."),
      OrderStatus.Cancelled => ("was cancelled", "Your order has been cancelled."),
      _ => null, // Pending: nothing has happened that the customer needs to hear about.
    };

    if (content is not { } c) return;

    this.outbox.Add(new OutboxEmail(order.User.Email, $"Your order {order.OrderNumber} {c.Subject}", this.BuildBody(order, c.Message)));
  }

  public async Task PaymentNeedsReview(Order order)
  {
    this.Raise(OrderEventKind.PaymentNeedsReview, order);

    var reason = order.Status == OrderStatus.Cancelled
      ? "A payment succeeded after this order was cancelled. The customer was charged but won't receive anything."
      : "A second payment succeeded for an order that was already paid. The customer was probably charged twice.";

    var body = $"<p>{Encode(reason)}</p><p>Please review it and refund the payment in Stripe if needed.</p>"
      + $"<ul><li>Order: <strong>{Encode(order.OrderNumber)}</strong></li><li>Status: {order.Status}</li>"
      + $"<li>Amount: {this.Money(order.TotalPrice)}</li><li>Customer: {Encode(order.User.Email)}</li></ul>"
      + this.OrderLink(order, "View the order");

    foreach (var email in await this.userRepository.GetAdminEmails())
      this.outbox.Add(new OutboxEmail(email, $"Action needed: payment for order {order.OrderNumber}", body));
  }

  private void Raise(OrderEventKind kind, Order order) =>
    this.events.Add(new OrderEvent(kind, order.Id, order.UserId, order.OrderNumber, order.Status));

  private string BuildBody(Order order, string message)
  {
    var html = new StringBuilder();
    html.Append($"<p>Hi {Encode(order.User.Username)},</p><p>{Encode(message)}</p>");
    html.Append($"<p><strong>Order {Encode(order.OrderNumber)}</strong></p><ul>");

    foreach (var item in order.OrderItems)
      html.Append($"<li>{Encode(item.ProductName)} &times; {item.Quantity}: {this.Money(item.LineTotal)}</li>");

    html.Append($"</ul><p>Total: <strong>{this.Money(order.TotalPrice)}</strong></p>");

    if (order.ShipTo is { } to && order.Status is (OrderStatus.Processing or OrderStatus.Shipping))
      html.Append($"<p>Delivering to: {Encode($"{to.RecipientName}, {to.HouseNo} {to.Street}, {to.City}, {to.State} {to.PostalCode}, {to.Country}")}</p>");

    html.Append(this.OrderLink(order, "View your order"));

    return html.ToString();
  }

  // Same site as the reset page, so there is only one frontend URL to configure.
  private string OrderLink(Order order, string text) =>
    Uri.TryCreate(this.resetSettings.FrontendResetUrl, UriKind.Absolute, out var site)
      ? $"<p><a href=\"{Encode(new Uri(site, $"/orders/{order.Id}").ToString())}\">{Encode(text)}</a></p>"
      : string.Empty;

  private string Money(decimal amount) =>
    Encode($"{this.currency} {amount.ToString("N2", CultureInfo.InvariantCulture)}".Trim());

  private static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
}
