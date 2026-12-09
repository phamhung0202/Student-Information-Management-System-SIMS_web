using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerSemesterRepository : ISemesterRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerSemesterRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<Semester?> GetByIdAsync(int id)
    {
        return await _context.Semesters.FindAsync(id);
    }

    public async Task<IEnumerable<Semester>> GetAllAsync()
    {
        return await _context.Semesters
            .AsNoTracking()
            .OrderBy(s => s.StartDate)
            .ToListAsync();
    }

    public async Task AddAsync(Semester semester)
    {
        await _context.Semesters.AddAsync(semester);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Semester semester)
    {
        _context.Semesters.Update(semester);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Semester semester)
    {
        _context.Semesters.Remove(semester);
        await _context.SaveChangesAsync();
    }
}
