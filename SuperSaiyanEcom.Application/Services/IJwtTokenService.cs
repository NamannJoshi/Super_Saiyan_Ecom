using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services;

public record TokenResult(string Token, DateTime ExpiresAt);

public interface IJwtTokenService
{
  TokenResult GenerateToken(User user);
}
