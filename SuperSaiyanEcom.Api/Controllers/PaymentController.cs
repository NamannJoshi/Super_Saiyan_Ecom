using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentController : ControllerBase
{
  private readonly IPaymentService paymentService;

  public PaymentController(IPaymentService paymentService)
  {
    this.paymentService = paymentService;
  }

  [HttpPost("initialize-payment")]
  [Authorize]
  [EnableRateLimiting(RateLimitPolicies.Checkout)]
  public async Task<ActionResult> InitPayment(PaymentRequestDto payload)
  {
    var url = await this.paymentService.RedirectToPaymentGateway(payload.OrderId, this.User.GetUserId());
    return this.Ok(url);
  }

  // Called by Stripe, not a user: protected by the Stripe signature check, not a JWT.
  [HttpPost("webhook")]
  [AllowAnonymous]
  [DisableRateLimiting]
  public async Task<ActionResult> ProcessPayment(CancellationToken cancellationToken)
  {
    var json = await new StreamReader(this.HttpContext.Request.Body).ReadToEndAsync(cancellationToken);
    var signature = this.Request.Headers["Stripe-Signature"].ToString();

    await this.paymentService.HandleStripeWebhook(json, signature, cancellationToken);
    return this.Ok();
  }
}
