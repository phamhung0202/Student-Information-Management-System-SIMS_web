using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface IDashboardRepository
{
    Task<(int TotalStudents, int TotalLecturers, int TotalCourses, int TotalEnrollments)> GetCountsAsync();
    Task<IEnumerable<(string Program, int Count)>> GetProgramDistributionAsync();
}

public interface IAcademicRecordRepository
{
    Task<AcademicRecord?> GetByIdAsync(int id);
    Task AddAsync(AcademicRecord record);
    Task UpdateAsync(AcademicRecord record);
    Task DeleteAsync(AcademicRecord record);
}
