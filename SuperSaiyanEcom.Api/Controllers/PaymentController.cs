using Microsoft.AspNetCore.Mvc;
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
  public async Task<ActionResult> InitPayment(PaymentRequestDto payload)
  {
    var url = await this.paymentService.RedirectToPaymentGateway(payload);
    return this.Ok(url);
  }

  [HttpPost("webhook")]
  public async Task<ActionResult> ProcessPayment(CancellationToken cancellationToken)
  {
    var json = await new StreamReader(this.HttpContext.Request.Body).ReadToEndAsync(cancellationToken);
    var signature = this.Request.Headers["Stripe-Signature"].ToString();

    await this.paymentService.HandleStripeWebhook(json, signature, cancellationToken);
    return this.Ok();
  }
}
