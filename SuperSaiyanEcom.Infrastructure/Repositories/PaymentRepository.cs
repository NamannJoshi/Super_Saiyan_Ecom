using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class PaymentRepository: Repository<Payment>, IPaymentRepository
{
  private readonly AppDbContext context;


  public PaymentRepository(AppDbContext context): base(context)
  {
    this.context = context;
  }

  public async Task<Payment?> GetById(Guid paymentId, CancellationToken cancellationToken)
  {
    return await this.context.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
  }

  public async Task<Guid?> GetOwnedOrderIdByCheckoutSessionId(string checkoutSessionId, Guid userId, CancellationToken cancellationToken)
  {
    return await this.context.Payments
      .Where(p => p.CheckoutSessionId == checkoutSessionId && p.Order.UserId == userId)
      .Select(p => (Guid?)p.OrderId)
      .FirstOrDefaultAsync(cancellationToken);
  }

  public async Task<bool> GetDuplicateEventByEventId(string eventId)
  {
    return await this.context.Payments.AnyAsync(p => p.PaymentEventId == eventId);
  }
}
