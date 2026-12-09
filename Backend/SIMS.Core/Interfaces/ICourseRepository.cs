using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface ICourseRepository
{
    Task<Course?> GetByIdAsync(int id);
    Task<Course?> GetByCourseCodeAsync(string courseCode);
    Task<IEnumerable<Course>> GetAllAsync();
    Task<IEnumerable<Course>> GetByLecturerIdAsync(int lecturerId);
    Task<(IEnumerable<Course> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm, 
        string? sortBy, 
        bool isDescending, 
        int pageNumber, 
        int pageSize);
    Task AddAsync(Course course);
    Task UpdateAsync(Course course);
    Task DeleteAsync(Course course);
    Task<bool> ExistsAsync(int id);
    Task<bool> CourseCodeExistsAsync(string courseCode, int? excludeId = null);
}
