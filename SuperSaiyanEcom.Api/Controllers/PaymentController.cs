using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentController : ControllerBase
{
  private readonly IPaymentService paymentService;
  private readonly IOrderService orderService;
  private readonly StripeOptions options;


  public PaymentController(IPaymentService paymentService, IOrderService orderService, IOptions<StripeOptions> options)
  {
    this.paymentService = paymentService;
    this.orderService = orderService;
    this.options = options.Value;

  }

  [HttpPost("initialize-payment")]
    public async Task<ActionResult> InitPayment(PaymentRequestDto payload)
    {
        var url = await this.paymentService.RedirectToPaymentGateway(payload);
        return this.Ok(url);
    }

  [HttpPost("webhook")]
  public async Task<ActionResult> ProcessPayment(CancellationToken cancellationToken)
{
    // return this.Ok(); 
    var json = await new StreamReader(this.HttpContext.Request.Body).ReadToEndAsync();

    // 1. Verify the signature to ensure the request is genuinely from Stripe
    var stripeEvent = EventUtility.ConstructEvent(
        json,
        Request.Headers["Stripe-Signature"],
        options.WebhookSecret,
        throwOnApiVersionMismatch: false
    );

    // We only care about these two specific payment intent events
    if (stripeEvent.Type != "payment_intent.succeeded" && 
        stripeEvent.Type != "payment_intent.payment_failed")
    {
        // Acknowledge other event types so Stripe doesn't retry
        return this.Ok(); 
    }

    // 2. Extract the PaymentIntent and metadata safely
    var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
    var paymentProviderId = paymentIntent.Id;
    if (paymentIntent?.Metadata == null ||
        !paymentIntent.Metadata.TryGetValue("OrderId", out var orderIdStr) || !Guid.TryParse(orderIdStr, out var orderId) ||
        !paymentIntent.Metadata.TryGetValue("PaymentId", out var paymentIdStr) || !Guid.TryParse(paymentIdStr, out var paymentId))
    {
        // Log warning if metadata is missing, but return Ok to stop retries
        return this.Ok(); 
    }

    // 3. Handle business logic based on the event type
    if (stripeEvent.Type == "payment_intent.succeeded")
    {
        await this.orderService.ConfirmOrder(orderId);
        await this.paymentService.ProcessPayment(paymentId, paymentProviderId, true, cancellationToken);
    }
    else if (stripeEvent.Type == "payment_intent.payment_failed")
    {
        await this.paymentService.ProcessPayment(paymentId, paymentProviderId, false, cancellationToken);
    }

    return this.Ok();
}
}
