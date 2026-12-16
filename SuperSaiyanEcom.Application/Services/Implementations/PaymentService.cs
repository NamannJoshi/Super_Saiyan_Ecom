using AutoMapper;
using Stripe.Checkout;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class PaymentService: IPaymentService
{
  private readonly IPaymentRepository paymentRepository;
  private readonly IMapper mapper;

  public PaymentService(IPaymentRepository paymentRepository, IMapper mapper)
  {
    this.paymentRepository = paymentRepository;
    this.mapper = mapper;
  }

public async Task<string> RedirectToPaymentGateway(PaymentRequestDto dto)
  {
    var options = new SessionCreateOptions
    {
        LineItems = new List<SessionLineItemOptions>
        {
            new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    UnitAmount = (long)(dto.TotalAmount * 100),
                    Currency = "inr",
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
        SuccessUrl = "http://localhost:5081/success?session_id={CHECKOUT_SESSION_ID}",
        CancelUrl = "http://localhost:5081/cancel", 
    };
    var service = new SessionService();
    Session session = service.Create(options);

    return session.Url;
  }
 
  public async Task ProcessPayment(Guid paymentId, string providerId, bool isSucceeded, CancellationToken cancellationToken)
  {
    var payment = await this.paymentRepository.GetById(paymentId, cancellationToken);
    payment.Status = isSucceeded ? PaymentStatus.Completed : PaymentStatus.Failed;

    payment.PaymentProviderId = providerId;
    await this.paymentRepository.SaveChangesAsync();
  }

  public async Task Create(PaymentDto payload)
  {
    var entity = this.mapper.Map<Payment>(payload);
    await this.paymentRepository.Create(entity);
  }
}
