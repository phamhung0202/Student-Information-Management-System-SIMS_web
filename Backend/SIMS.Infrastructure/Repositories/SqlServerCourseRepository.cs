using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.Infrastructure.Repositories;

public class SqlServerCourseRepository : ICourseRepository
{
    private readonly SIMSDbContext _context;

    public SqlServerCourseRepository(SIMSDbContext context)
    {
        _context = context;
    }

    public async Task<Course?> GetByIdAsync(int id)
    {
        return await _context.Courses
            .Include(c => c.Lecturer)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .FirstOrDefaultAsync(c => c.CourseId == id);
    }

    public async Task<Course?> GetByCourseCodeAsync(string courseCode)
    {
        return await _context.Courses
            .Include(c => c.Lecturer)
            .FirstOrDefaultAsync(c => c.CourseCode.ToLower() == courseCode.ToLower());
    }

    public async Task<IEnumerable<Course>> GetAllAsync()
    {
        return await _context.Courses
            .AsNoTracking()
            .Include(c => c.Lecturer)
            .Include(c => c.Enrollments)
            .ToListAsync();
    }

    public async Task<IEnumerable<Course>> GetByLecturerIdAsync(int lecturerId)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(c => c.LecturerId == lecturerId)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.AcademicRecords)
            .ToListAsync();
    }

    public async Task<(IEnumerable<Course> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize)
    {
        var query = _context.Courses
            .AsNoTracking()
            .Include(c => c.Lecturer)
            .Include(c => c.Enrollments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.CourseName.ToLower().Contains(term) ||
                c.CourseCode.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();

        query = (sortBy?.ToLower()) switch
        {
            "coursename" => isDescending ? query.OrderByDescending(c => c.CourseName) : query.OrderBy(c => c.CourseName),
            _ => isDescending ? query.OrderByDescending(c => c.CourseCode) : query.OrderBy(c => c.CourseCode)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(Course course)
    {
        await _context.Courses.AddAsync(course);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Course course)
    {
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Course course)
    {
        var enrollments = await _context.Enrollments
            .Where(enrollment => enrollment.CourseId == course.CourseId)
            .ToListAsync();
        var enrollmentIds = enrollments.Select(enrollment => enrollment.EnrollmentId).ToArray();
        var academicRecords = await _context.AcademicRecords
            .Where(record => enrollmentIds.Contains(record.EnrollmentId))
            .ToListAsync();
        var classCourses = await _context.ClassCourses
            .Where(classCourse => classCourse.CourseId == course.CourseId)
            .ToListAsync();

        _context.AcademicRecords.RemoveRange(academicRecords);
        _context.Enrollments.RemoveRange(enrollments);
        _context.ClassCourses.RemoveRange(classCourses);
        _context.Courses.Remove(course);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Courses.AnyAsync(c => c.CourseId == id);
    }

    public async Task<bool> CourseCodeExistsAsync(string courseCode, int? excludeId = null)
    {
        var query = _context.Courses.Where(c => c.CourseCode.ToLower() == courseCode.ToLower());
        if (excludeId.HasValue)
        {
            query = query.Where(c => c.CourseId != excludeId.Value);
        }
        return await query.AnyAsync();
    }
}
