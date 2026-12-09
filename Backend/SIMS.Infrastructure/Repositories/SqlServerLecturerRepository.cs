using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerLecturerRepository : ILecturerRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerLecturerRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<Lecturer?> GetByIdAsync(int id)
    {
        return await _context.Lecturers
            .Include(l => l.Courses)
                .ThenInclude(c => c.Enrollments)
            .Include(l => l.UserAccount)
            .FirstOrDefaultAsync(l => l.PersonId == id);
    }

    public async Task<Lecturer?> GetByStaffNumberAsync(string staffNumber)
    {
        return await _context.Lecturers
            .Include(l => l.Courses)
            .FirstOrDefaultAsync(l => l.StaffNumber.ToLower() == staffNumber.ToLower());
    }

    public async Task<Lecturer?> GetByEmailAsync(string email)
    {
        return await _context.Lecturers
            .Include(l => l.Courses)
            .FirstOrDefaultAsync(l => l.Email.ToLower() == email.ToLower());
    }

    public async Task<IEnumerable<Lecturer>> GetAllAsync()
    {
        return await _context.Lecturers
            .AsNoTracking()
            .Include(l => l.Courses)
            .OrderBy(l => l.FullName)
            .ToListAsync();
    }

    public async Task<IEnumerable<Lecturer>> GetWithoutUserAccountAsync()
    {
        return await _context.Lecturers
            .Where(lecturer => !_context.UserAccounts.Any(account => account.PersonId == lecturer.PersonId))
            .ToListAsync();
    }

    public async Task<(IEnumerable<Lecturer> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        string? department,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var query = _context.Lecturers
            .AsNoTracking()
            .Include(l => l.Courses)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(l =>
                l.FullName.ToLower().Contains(search) ||
                l.StaffNumber.ToLower().Contains(search) ||
                l.Email.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(l => l.Department == department.Trim());
        }

        var totalCount = await query.CountAsync();

        query = sortBy?.ToLower() switch
        {
            "staffnumber" => isDescending ? query.OrderByDescending(l => l.StaffNumber) : query.OrderBy(l => l.StaffNumber),
            "email" => isDescending ? query.OrderByDescending(l => l.Email) : query.OrderBy(l => l.Email),
            "department" => isDescending ? query.OrderByDescending(l => l.Department) : query.OrderBy(l => l.Department),
            _ => isDescending ? query.OrderByDescending(l => l.FullName) : query.OrderBy(l => l.FullName)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(Lecturer lecturer)
    {
        await _context.Lecturers.AddAsync(lecturer);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Lecturer lecturer)
    {
        _context.Lecturers.Update(lecturer);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Lecturer lecturer)
    {
        // Unassign courses assigned to this lecturer before deletion
        var courses = await _context.Courses.Where(c => c.LecturerId == lecturer.PersonId).ToListAsync();
        foreach (var c in courses)
        {
            c.LecturerId = null;
        }

        _context.Lecturers.Remove(lecturer);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Lecturers.AnyAsync(l => l.PersonId == id);
    }

    public async Task<bool> StaffNumberExistsAsync(string staffNumber, int? excludeId = null)
    {
        var query = _context.Lecturers.Where(l => l.StaffNumber.ToLower() == staffNumber.ToLower());
        if (excludeId.HasValue)
            query = query.Where(l => l.PersonId != excludeId.Value);

        return await query.AnyAsync();
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        var query = _context.People.Where(p => p.Email.ToLower() == email.ToLower());
        if (excludeId.HasValue)
            query = query.Where(p => p.PersonId != excludeId.Value);

        return await query.AnyAsync();
    }

    public async Task<string?> GetMaxStaffNumberAsync(string prefix)
    {
        var numbers = await _context.Lecturers
            .AsNoTracking()
            .Where(l => l.StaffNumber != null && l.StaffNumber.StartsWith(prefix))
            .Select(l => l.StaffNumber)
            .ToListAsync();

        return numbers
            .OrderByDescending(n => n.Length)
            .ThenByDescending(n => n)
            .FirstOrDefault();
    }
}
