using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByIdAsync(int userId);
    Task<UserAccount?> GetByUsernameAsync(string username);
    Task<UserAccount?> GetByPersonIdAsync(int personId);
    Task<IEnumerable<UserAccount>> GetAllAsync();
    Task AddAsync(UserAccount userAccount);
    Task UpdateAsync(UserAccount userAccount);
    Task DeleteAsync(UserAccount userAccount);
    Task<bool> UsernameExistsAsync(string username, int? excludeUserId = null);
}
