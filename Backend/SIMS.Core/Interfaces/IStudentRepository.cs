using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int id);
    Task<Student?> GetByStudentNumberAsync(string studentNumber);
    Task<Student?> GetByEmailAsync(string email);
    Task<IEnumerable<Student>> GetAllAsync();
    Task<IEnumerable<Student>> GetWithoutUserAccountAsync();
    Task<(IEnumerable<Student> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm, 
        string? academicProgram, 
        string? sortBy, 
        bool isDescending, 
        int pageNumber, 
        int pageSize);
    Task AddAsync(Student student);
    Task UpdateAsync(Student student);
    Task DeleteAsync(Student student);
    Task<bool> ExistsAsync(int id);
    Task<bool> StudentNumberExistsAsync(string studentNumber, int? excludeId = null);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<string?> GetMaxStudentNumberAsync(string prefix);
}
