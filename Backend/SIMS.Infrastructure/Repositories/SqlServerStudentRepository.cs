using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerStudentRepository : IStudentRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerStudentRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<Student?> GetByIdAsync(int id)
    {
        return await _context.Students
            .Include(s => s.UserAccount)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .FirstOrDefaultAsync(s => s.PersonId == id);
    }

    public async Task<Student?> GetByStudentNumberAsync(string studentNumber)
    {
        return await _context.Students
            .Include(s => s.UserAccount)
            .FirstOrDefaultAsync(s => s.StudentNumber == studentNumber);
    }

    public async Task<Student?> GetByEmailAsync(string email)
    {
        return await _context.Students
            .Include(s => s.UserAccount)
            .FirstOrDefaultAsync(s => s.Email.ToLower() == email.ToLower());
    }

    public async Task<IEnumerable<Student>> GetAllAsync()
    {
        return await _context.Students
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Student>> GetWithoutUserAccountAsync()
    {
        return await _context.Students
            .Where(student => !_context.UserAccounts.Any(account => account.PersonId == student.PersonId))
            .ToListAsync();
    }

    public async Task<(IEnumerable<Student> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        string? academicProgram,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var query = _context.Students
            .AsNoTracking()
            .Include(s => s.Enrollments)
            .AsQueryable();

        // 1. Search filter
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(s =>
                s.FullName.ToLower().Contains(term) ||
                s.StudentNumber.ToLower().Contains(term) ||
                s.Email.ToLower().Contains(term));
        }

        // 2. Academic program filter
        if (!string.IsNullOrWhiteSpace(academicProgram))
        {
            query = query.Where(s => s.AcademicProgram == academicProgram);
        }

        var totalCount = await query.CountAsync();

        // 3. Sorting
        query = (sortBy?.ToLower()) switch
        {
            "fullname" => isDescending ? query.OrderByDescending(s => s.FullName) : query.OrderBy(s => s.FullName),
            "email" => isDescending ? query.OrderByDescending(s => s.Email) : query.OrderBy(s => s.Email),
            "academicprogram" => isDescending ? query.OrderByDescending(s => s.AcademicProgram) : query.OrderBy(s => s.AcademicProgram),
            _ => isDescending ? query.OrderByDescending(s => s.StudentNumber) : query.OrderBy(s => s.StudentNumber)
        };

        // 4. Pagination
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(Student student)
    {
        await _context.Students.AddAsync(student);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Student student)
    {
        _context.Students.Update(student);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Student student)
    {
        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Students.AnyAsync(s => s.PersonId == id);
    }

    public async Task<bool> StudentNumberExistsAsync(string studentNumber, int? excludeId = null)
    {
        var query = _context.Students.Where(s => s.StudentNumber == studentNumber);
        if (excludeId.HasValue)
        {
            query = query.Where(s => s.PersonId != excludeId.Value);
        }
        return await query.AnyAsync();
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        var query = _context.People.Where(p => p.Email.ToLower() == email.ToLower());
        if (excludeId.HasValue)
        {
            query = query.Where(p => p.PersonId != excludeId.Value);
        }
        return await query.AnyAsync();
    }

    public async Task<string?> GetMaxStudentNumberAsync(string prefix)
    {
        var numbers = await _context.Students
            .AsNoTracking()
            .Where(s => s.StudentNumber != null && s.StudentNumber.StartsWith(prefix))
            .Select(s => s.StudentNumber)
            .ToListAsync();

        return numbers
            .OrderByDescending(n => n.Length)
            .ThenByDescending(n => n)
            .FirstOrDefault();
    }
}
