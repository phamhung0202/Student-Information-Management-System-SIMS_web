using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerUserAccountRepository : IUserAccountRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerUserAccountRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<UserAccount?> GetByIdAsync(int userId)
    {
        return await _context.UserAccounts
            .Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.UserId == userId);
    }

    public async Task<UserAccount?> GetByUsernameAsync(string username)
    {
        return await _context.UserAccounts
            .Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
    }

    public async Task<UserAccount?> GetByPersonIdAsync(int personId)
    {
        return await _context.UserAccounts
            .Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.PersonId == personId);
    }

    public async Task<IEnumerable<UserAccount>> GetAllAsync()
    {
        return await _context.UserAccounts
            .AsNoTracking()
            .Include(u => u.Person)
            .ToListAsync();
    }

    public async Task AddAsync(UserAccount userAccount)
    {
        await _context.UserAccounts.AddAsync(userAccount);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserAccount userAccount)
    {
        _context.UserAccounts.Update(userAccount);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(UserAccount userAccount)
    {
        _context.UserAccounts.Remove(userAccount);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UsernameExistsAsync(string username, int? excludeUserId = null)
    {
        var query = _context.UserAccounts.Where(u => u.Username.ToLower() == username.ToLower());
        if (excludeUserId.HasValue)
        {
            query = query.Where(u => u.UserId != excludeUserId.Value);
        }
        return await query.AnyAsync();
    }
}
