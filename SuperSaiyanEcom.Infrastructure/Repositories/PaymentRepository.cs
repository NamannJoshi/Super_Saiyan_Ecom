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
}
