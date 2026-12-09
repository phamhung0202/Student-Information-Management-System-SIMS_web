using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAdminActions
{
    Task<PagedResultDto<StudentDto>> GetStudentsPagedAsync(
        string? searchTerm, 
        string? academicProgram, 
        string? sortBy, 
        bool isDescending, 
        int pageNumber, 
        int pageSize);
    Task<StudentDto?> GetStudentByIdAsync(int id);
    Task<StudentDto> RegisterStudentAsync(CreateStudentDto dto);
    Task<StudentDto> UpdateStudentAsync(int id, UpdateStudentDto dto);
    Task<bool> DeleteStudentAsync(int id);

    Task<PagedResultDto<CourseDto>> GetCoursesPagedAsync(
        string? searchTerm, 
        string? sortBy, 
        bool isDescending, 
        int pageNumber, 
        int pageSize);
    Task<CourseDto?> GetCourseByIdAsync(int id);
    Task<CourseDto> CreateCourseAsync(CreateCourseDto dto);
    Task<CourseDto> UpdateCourseAsync(int id, UpdateCourseDto dto);
    Task<bool> DeleteCourseAsync(int id);

    Task<PagedResultDto<LecturerDto>> GetLecturersPagedAsync(
        string? searchTerm,
        string? department,
        string? sortBy,
        bool isDescending,
        int pageNumber,
        int pageSize);
    Task<IEnumerable<LecturerDto>> GetAllLecturersAsync();
    Task<LecturerDto?> GetLecturerByIdAsync(int id);
    Task<LecturerDto> CreateLecturerAsync(CreateLecturerDto dto);
    Task<LecturerDto> UpdateLecturerAsync(int id, UpdateLecturerDto dto);
    Task<bool> DeleteLecturerAsync(int id);
    Task<bool> AssignCoursesToLecturerAsync(int lecturerId, List<int> courseIds);

    Task<PagedResultDto<EnrollmentDto>> GetEnrollmentsPagedAsync(
        int? studentId, 
        int? courseId, 
        int pageNumber, 
        int pageSize);
    Task<EnrollmentDto> AssignStudentToCourseAsync(CreateEnrollmentDto dto);
    Task<bool> RemoveStudentFromCourseAsync(int enrollmentId);

    // Semesters
    Task<IEnumerable<SemesterDto>> GetAllSemestersAsync();
    Task<SemesterDto?> GetSemesterByIdAsync(int id);
    Task<SemesterDto> CreateSemesterAsync(CreateSemesterDto dto);
    Task<SemesterDto> UpdateSemesterAsync(int id, UpdateSemesterDto dto);
    Task<bool> DeleteSemesterAsync(int id);

    // Cohorts & Classes
    Task<IEnumerable<CohortDto>> GetAllCohortsAsync();
    Task<CohortDto> CreateCohortAsync(CreateCohortDto dto);
    Task<IEnumerable<ClassDto>> GetAllClassesAsync();
    Task<ClassDto?> GetClassByIdAsync(int classId);
    Task<ClassDto> CreateClassAsync(CreateClassDto dto);
    Task<bool> DeleteClassAsync(int classId);
    Task<IEnumerable<ClassStudentDto>> GetClassStudentsAsync(int classId);
    Task<IEnumerable<StudentDto>> GetCandidateStudentsForClassAsync(int classId);
    Task<bool> AddStudentsToClassAsync(int classId, AddStudentsToClassDto dto);
    Task<bool> RemoveStudentFromClassAsync(int classId, int studentId);
    Task<bool> TransferStudentClassAsync(int fromClassId, TransferStudentClassDto dto);
    Task<IEnumerable<ClassCourseDto>> GetClassCoursesAsync(int classId);
    Task<ClassCourseDto> AssignClassCourseAsync(int classId, AssignClassCourseDto dto);
    Task<bool> RemoveClassCourseAsync(int classId, int classCourseId);

    Task<DashboardStatsDto> GetDashboardStatsAsync();
}
