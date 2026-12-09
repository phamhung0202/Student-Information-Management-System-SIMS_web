using SIMS.Core.Entities;

namespace SIMS.Application.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(UserAccount user);
}
