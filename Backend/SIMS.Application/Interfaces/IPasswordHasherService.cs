using SIMS.Core.Entities;

namespace SIMS.Application.Interfaces;

public interface IPasswordHasherService
{
    string HashPassword(UserAccount user, string password);
    bool VerifyPassword(UserAccount user, string hashedPassword, string providedPassword);
}
