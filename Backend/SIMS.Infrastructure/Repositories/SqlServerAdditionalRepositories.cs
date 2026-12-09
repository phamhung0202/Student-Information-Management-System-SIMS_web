using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerDashboardRepository : IDashboardRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerDashboardRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<(int TotalStudents, int TotalLecturers, int TotalCourses, int TotalEnrollments)> GetCountsAsync()
    {
        var students = await _context.Students.CountAsync();
        var lecturers = await _context.Lecturers.CountAsync();
        var courses = await _context.Courses.CountAsync();
        var enrollments = await _context.Enrollments.CountAsync();

        return (students, lecturers, courses, enrollments);
    }

    public async Task<IEnumerable<(string Program, int Count)>> GetProgramDistributionAsync()
    {
        var raw = await _context.Students
            .AsNoTracking()
            .GroupBy(s => s.AcademicProgram)
            .Select(g => new { Program = string.IsNullOrWhiteSpace(g.Key) ? "Uncategorized" : g.Key, Count = g.Count() })
            .ToListAsync();

        return raw.Select(r => (r.Program, r.Count));
    }
}

public class SqlServerAcademicRecordRepository : IAcademicRecordRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerAcademicRecordRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<AcademicRecord?> GetByIdAsync(int id)
    {
        return await _context.AcademicRecords
            .Include(r => r.Enrollment)
                .ThenInclude(e => e.Course)
            .FirstOrDefaultAsync(r => r.RecordId == id);
    }

    public async Task AddAsync(AcademicRecord record)
    {
        await _context.AcademicRecords.AddAsync(record);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AcademicRecord record)
    {
        _context.AcademicRecords.Update(record);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(AcademicRecord record)
    {
        _context.AcademicRecords.Remove(record);
        await _context.SaveChangesAsync();
    }
}
