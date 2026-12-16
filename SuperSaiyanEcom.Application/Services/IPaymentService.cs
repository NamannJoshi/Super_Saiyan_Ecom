using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IPaymentService
{
  Task<string> RedirectToPaymentGateway(PaymentRequestDto dto);
  Task ProcessPayment(Guid paymentId, string providerId, bool isSucceeded, CancellationToken cancellationToken);
  Task Create(PaymentDto payload);
}
