using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IStudentActions
{
    Task<StudentDto?> GetStudentProfileAsync(int studentPersonId);
    Task<IEnumerable<EnrollmentDto>> GetEnrolledCoursesAsync(int studentPersonId);
    Task<IEnumerable<AcademicRecordDto>> GetPersonalAcademicRecordsAsync(int studentPersonId);
}
