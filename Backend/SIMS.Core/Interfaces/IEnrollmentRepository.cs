using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByIdAsync(int id);
    Task<Enrollment?> GetByStudentAndCourseAsync(int studentId, int courseId);
    Task<IEnumerable<Enrollment>> GetByStudentIdAsync(int studentId);
    Task<IEnumerable<Enrollment>> GetByCourseIdAsync(int courseId);
    Task<(IEnumerable<Enrollment> Items, int TotalCount)> GetPagedAsync(
        int? studentId,
        int? courseId,
        int pageNumber, 
        int pageSize);
    Task AddAsync(Enrollment enrollment);
    Task UpdateAsync(Enrollment enrollment);
    Task DeleteAsync(Enrollment enrollment);
    Task<bool> ExistsAsync(int studentId, int courseId);
}
