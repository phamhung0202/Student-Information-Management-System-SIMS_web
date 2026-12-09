using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface ILecturerRepository
{
    Task<Lecturer?> GetByIdAsync(int id);
    Task<Lecturer?> GetByStaffNumberAsync(string staffNumber);
    Task<Lecturer?> GetByEmailAsync(string email);
    Task<IEnumerable<Lecturer>> GetAllAsync();
    Task<IEnumerable<Lecturer>> GetWithoutUserAccountAsync();
    Task<(IEnumerable<Lecturer> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        string? department,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize);
    Task AddAsync(Lecturer lecturer);
    Task UpdateAsync(Lecturer lecturer);
    Task DeleteAsync(Lecturer lecturer);
    Task<bool> ExistsAsync(int id);
    Task<bool> StaffNumberExistsAsync(string staffNumber, int? excludeId = null);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<string?> GetMaxStaffNumberAsync(string prefix);
}
