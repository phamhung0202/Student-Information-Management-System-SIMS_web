using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface ISemesterRepository
{
    Task<Semester?> GetByIdAsync(int id);
    Task<IEnumerable<Semester>> GetAllAsync();
    Task AddAsync(Semester semester);
    Task UpdateAsync(Semester semester);
    Task DeleteAsync(Semester semester);
}
