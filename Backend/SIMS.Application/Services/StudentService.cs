using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Core.Interfaces;

namespace SIMS.Application.Services;

public class StudentService : IStudentActions
{
    private readonly IStudentRepository _studentRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IClassRepository _classRepository;

    public StudentService(
        IStudentRepository studentRepository,
        IEnrollmentRepository enrollmentRepository,
        IClassRepository classRepository)
    {
        _studentRepository = studentRepository;
        _enrollmentRepository = enrollmentRepository;
        _classRepository = classRepository;
    }

    public async Task<StudentDto?> GetStudentProfileAsync(int studentPersonId)
    {
        var student = await _studentRepository.GetByIdAsync(studentPersonId);
        if (student == null) return null;

        return new StudentDto
        {
            PersonId = student.PersonId,
            FullName = student.FullName,
            Email = student.Email,
            StudentNumber = student.StudentNumber,
            AcademicProgram = student.AcademicProgram,
            EnrolledCoursesCount = student.Enrollments.Count,
            HasUserAccount = student.UserAccount != null,
            Username = student.UserAccount?.Username
        };
    }

    public async Task<IEnumerable<EnrollmentDto>> GetEnrolledCoursesAsync(int studentPersonId)
    {
        var enrollments = await _enrollmentRepository.GetByStudentIdAsync(studentPersonId);
        var termsByClass = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var className in enrollments.Select(enrollment => enrollment.ClassName).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var classEntity = await _classRepository.GetClassByCodeAsync(className);
            termsByClass[className] = classEntity?.Semester == null
                ? string.Empty
                : $"{classEntity.Semester.SemesterName} {classEntity.Semester.AcademicYear}".Trim();
        }

        return enrollments.Select(e =>
        {
            var singleRecord = e.AcademicRecords.FirstOrDefault();
            var semester = e.Semester.Trim();
            var classTerm = termsByClass.GetValueOrDefault(e.ClassName, string.Empty);
            return new EnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                StudentId = e.StudentId,
                StudentName = e.Student?.FullName ?? string.Empty,
                StudentNumber = e.Student?.StudentNumber ?? string.Empty,
                StudentEmail = e.Student?.Email ?? string.Empty,
                CourseId = e.CourseId,
                CourseName = e.Course?.CourseName ?? string.Empty,
                CourseCode = e.Course?.CourseCode ?? string.Empty,
                ClassName = e.ClassName,
                Semester = e.Semester,
                AcademicTerm = HasAcademicYear(semester) || string.IsNullOrEmpty(classTerm) ? semester : classTerm,
                EnrollmentDate = e.EnrollmentDate,
                LecturerName = e.Course?.Lecturer?.FullName,
                FinalGrade = singleRecord?.Grade,
                Comment = singleRecord?.Comment,
                Status = singleRecord != null
                    ? (singleRecord.Grade.HasValue ? (singleRecord.Grade >= 5.0m ? "Passed" : "Not Passed") : "Studying")
                    : "Studying"
            };
        });
    }

    private static bool HasAcademicYear(string semester) =>
        semester.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(part => part.Count(char.IsDigit) >= 4);

    public async Task<IEnumerable<AcademicRecordDto>> GetPersonalAcademicRecordsAsync(int studentPersonId)
    {
        var enrollments = await _enrollmentRepository.GetByStudentIdAsync(studentPersonId);

        return enrollments
            .SelectMany(e => e.AcademicRecords)
            .Select(r => new AcademicRecordDto
            {
                RecordId = r.RecordId,
                EnrollmentId = r.EnrollmentId,
                AssessmentName = r.AssessmentName,
                Grade = r.Grade,
                Comment = r.Comment,
                Result = r.Grade.HasValue ? (r.Grade >= 5.0m ? "Passed" : "Not Passed") : "Studying"
            });
    }
}
