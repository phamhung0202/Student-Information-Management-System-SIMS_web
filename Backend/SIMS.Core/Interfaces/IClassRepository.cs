using SIMS.Core.Entities;

namespace SIMS.Core.Interfaces;

public interface IClassRepository
{
    Task<IEnumerable<Cohort>> GetAllCohortsAsync();
    Task<Cohort?> GetCohortByCodeAsync(string cohortCode);
    Task AddCohortAsync(Cohort cohort);
    Task<string> GetNextCohortCodeAsync();

    Task<IEnumerable<ClassEntity>> GetAllClassesAsync();
    Task<ClassEntity?> GetClassByIdAsync(int classId);
    Task<ClassEntity?> GetClassByCodeAsync(string classCode);
    Task<IEnumerable<ClassEntity>> GetClassesByMajorAsync(string major);
    Task AddClassAsync(ClassEntity classEntity);
    Task DeleteClassAsync(int classId);
    Task<string> GenerateNextClassCodeAsync(string major, string cohortCode);

    Task<IEnumerable<ClassStudent>> GetClassStudentsAsync(int classId);
    Task<IEnumerable<int>> GetAssignedStudentIdsInCohortAsync(string cohortCode);
    Task AddStudentsToClassAsync(int classId, List<int> studentIds);
    Task RemoveStudentFromClassAsync(int classId, int studentId);
    Task TransferStudentAsync(int fromClassId, int toClassId, int studentId);

    Task<IEnumerable<ClassCourse>> GetClassCoursesAsync(int classId);
    Task<ClassCourse?> GetClassCourseAsync(int classId, int courseId, string semester);
    Task<IEnumerable<ClassCourse>> GetClassCoursesByLecturerAsync(int lecturerPersonId);
    Task AddClassCourseAsync(ClassCourse classCourse);
    Task RemoveClassCourseAsync(int classCourseId);
}
