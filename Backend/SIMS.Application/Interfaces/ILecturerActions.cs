using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface ILecturerActions
{
    Task<LecturerDto?> GetLecturerProfileAsync(int lecturerPersonId);
    Task<IEnumerable<CourseDto>> GetAssignedCoursesAsync(int lecturerPersonId);
    Task<IEnumerable<ClassCourseDto>> GetAssignedClassCoursesAsync(int lecturerPersonId);
    Task<IEnumerable<EnrollmentDto>> GetStudentsInCourseAsync(int lecturerPersonId, int courseId);
    Task<IEnumerable<EnrollmentDto>> GetStudentsInClassCourseAsync(int lecturerPersonId, string classCode, int courseId, string semester);
    Task<EnrollmentDto> SubmitStudentGradeAsync(int lecturerPersonId, SubmitGradeDto dto);
    Task<AcademicRecordDto> RecordAssessmentGradeAsync(int lecturerPersonId, CreateAcademicRecordDto dto);
    Task<AcademicRecordDto> UpdateAcademicRecordAsync(int lecturerPersonId, int recordId, UpdateAcademicRecordDto dto);
    Task<bool> DeleteAcademicRecordAsync(int lecturerPersonId, int recordId);
}
