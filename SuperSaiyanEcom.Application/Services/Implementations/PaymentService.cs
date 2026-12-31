using AutoMapper;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class PaymentService: IPaymentService
{
  private readonly IPaymentRepository paymentRepository;
  private readonly IOrderRepository orderRepository;
  private readonly IMapper mapper;
  private readonly IOrderService orderService;
  private readonly IUnitOfWork unitOfWork;
  private readonly StripeOptions stripeOptions;

  public PaymentService(
    IPaymentRepository paymentRepository,
    IOrderRepository orderRepository,
    IOrderService orderService,
    IUnitOfWork unitOfWork,
    IOptions<StripeOptions> stripeOptions,
    IMapper mapper)
  {
    this.paymentRepository = paymentRepository;
    this.orderRepository = orderRepository;
    this.orderService = orderService;
    this.unitOfWork = unitOfWork;
    this.stripeOptions = stripeOptions.Value;
    this.mapper = mapper;
  }

  public async Task<string> RedirectToPaymentGateway(Guid orderId, Guid userId)
  {
    // The order, its owner and the amount all come from the database, never from the client.
    var order = await this.orderRepository.GetById(orderId);

    // 404 for someone else's order so ids can't be probed.
    if (order is null || order.UserId != userId)
      throw new NotFoundException("order doesn't exist.");

    if (order.Status != OrderStatus.Pending || order.ExpiresAt <= DateTime.UtcNow)
      throw new InvalidOperationException("only a pending, unexpired order can be paid.");

    var payment = order.AddPayment("Stripe");
    order.ExpiresAt = DateTime.UtcNow.AddMinutes(10);
    await this.orderRepository.SaveChangesAsync();

    var dto = new { OrderId = order.Id, PaymentId = payment.Id, TotalAmount = order.TotalPrice };

    var options = new SessionCreateOptions
    {
        LineItems = new List<SessionLineItemOptions>
        {
            new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    UnitAmount = (long)Math.Round(dto.TotalAmount * 100, MidpointRounding.AwayFromZero),
                    Currency = this.stripeOptions.Currency,
                    ProductData = new SessionLineItemPriceDataProductDataOptions // <--- Note the updated shorter name
                    {
                        Name = "E-Commerce Order",
                    },
                },
                Quantity = 1,
            },
        },
        Mode = "payment",
        Metadata = new Dictionary<string, string>
        {
            { "OrderId", dto.OrderId.ToString() },
            { "PaymentId", dto.PaymentId.ToString() }
        },
        // payment_intent.* webhooks carry the PaymentIntent's metadata, not the Session's.
        PaymentIntentData = new SessionPaymentIntentDataOptions
        {
            Metadata = new Dictionary<string, string>
            {
                { "OrderId", dto.OrderId.ToString() },
                { "PaymentId", dto.PaymentId.ToString() }
            },
        },
        SuccessUrl = this.stripeOptions.SuccessUrl,
        CancelUrl = this.stripeOptions.CancelUrl,
    };
    var service = new SessionService(new StripeClient(this.stripeOptions.SecretKey));
    Session session = service.Create(options);

    payment.CheckoutSessionId = session.Id;
    await this.orderRepository.SaveChangesAsync();

    return session.Url;
  }

  public async Task<CheckoutSessionDto> GetCheckoutSession(string checkoutSessionId, Guid userId, CancellationToken cancellationToken)
  {
    var orderId = await this.paymentRepository.GetOwnedOrderIdByCheckoutSessionId(checkoutSessionId, userId, cancellationToken)
      ?? throw new NotFoundException("checkout session doesn't exist.");

    return new CheckoutSessionDto { OrderId = orderId };
  }
 
  public async Task HandleStripeWebhook(string json, string signature, CancellationToken cancellationToken)
  {
    // 1. Verify the signature to ensure the request is genuinely from Stripe.
    var stripeEvent = EventUtility.ConstructEvent(json, signature, this.stripeOptions.WebhookSecret, throwOnApiVersionMismatch: false);

    var isSucceeded = stripeEvent.Type == EventTypes.PaymentIntentSucceeded;
    var isFailed = stripeEvent.Type == EventTypes.PaymentIntentPaymentFailed;

    // Acknowledge other event types so Stripe doesn't retry.
    if (!isSucceeded && !isFailed) return;

    // 2. Extract the PaymentIntent and our metadata. Missing metadata isn't retryable: ignore.
    if (stripeEvent.Data.Object is not PaymentIntent paymentIntent ||
        paymentIntent.Metadata == null ||
        !paymentIntent.Metadata.TryGetValue("OrderId", out var orderIdStr) || !Guid.TryParse(orderIdStr, out var orderId) ||
        !paymentIntent.Metadata.TryGetValue("PaymentId", out var paymentIdStr) || !Guid.TryParse(paymentIdStr, out var paymentId))
    {
      return;
    }

    // 3. Record the result and confirm the order atomically: either both happen or neither,
    //    and an exception makes Stripe redeliver the event.
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var payment = await this.paymentRepository.GetById(paymentId, cancellationToken)
        ?? throw new InvalidOperationException("payment cannot be processed, as payment record cannot be found.");

      if (payment.PaymentEventId == stripeEvent.Id) return;       // duplicate delivery
      if (payment.Status == PaymentStatus.Completed) return;      // never downgrade a paid payment

      payment.Status = isSucceeded ? PaymentStatus.Completed : PaymentStatus.Failed;
      payment.PaymentProviderId = paymentIntent.Id;
      payment.PaymentEventId = stripeEvent.Id;
      await this.paymentRepository.SaveChangesAsync(cancellationToken);

      if (isSucceeded)
      {
        // Joins this transaction (see UnitOfWork).
        await this.orderService.ConfirmOrder(orderId);
      }
    }, cancellationToken);
  }

  public async Task Create(PaymentDto payload)
  {
    var entity = this.mapper.Map<Payment>(payload);
    await this.paymentRepository.Create(entity);
  }
}
