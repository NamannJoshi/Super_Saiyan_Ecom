using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IPaymentRepository: IRepository<Payment>
{
  Task<Payment?> GetById(Guid paymentId, CancellationToken cancellationToken);
  Task<bool> GetDuplicateEventByEventId(string eventId);
}
