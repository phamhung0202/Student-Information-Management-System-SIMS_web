using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;

namespace SIMS.Application.Services;

public class LecturerService : ILecturerActions
{
    private readonly ICourseRepository _courseRepository;
    private readonly ILecturerRepository _lecturerRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IAcademicRecordRepository _academicRecordRepository;
    private readonly IClassRepository _classRepository;

    public LecturerService(
        ICourseRepository courseRepository,
        ILecturerRepository lecturerRepository,
        IEnrollmentRepository enrollmentRepository,
        IAcademicRecordRepository academicRecordRepository,
        IClassRepository classRepository)
    {
        _courseRepository = courseRepository;
        _lecturerRepository = lecturerRepository;
        _enrollmentRepository = enrollmentRepository;
        _academicRecordRepository = academicRecordRepository;
        _classRepository = classRepository;
    }

    public async Task<LecturerDto?> GetLecturerProfileAsync(int lecturerPersonId)
    {
        var l = await _lecturerRepository.GetByIdAsync(lecturerPersonId);
        if (l == null) return null;

        return new LecturerDto
        {
            PersonId = l.PersonId,
            FullName = l.FullName,
            Email = l.Email,
            StaffNumber = l.StaffNumber,
            Department = l.Department,
            AssignedCoursesCount = l.Courses.Count,
            AssignedCourses = l.Courses.Select(c => new CourseDto
            {
                CourseId = c.CourseId,
                CourseName = c.CourseName,
                CourseCode = c.CourseCode,
                LecturerId = c.LecturerId,
                LecturerName = l.FullName,
                EnrolledStudentsCount = c.Enrollments.Count
            }).ToList()
        };
    }

    public async Task<IEnumerable<CourseDto>> GetAssignedCoursesAsync(int lecturerPersonId)
    {
        var courses = await _courseRepository.GetByLecturerIdAsync(lecturerPersonId);

        return courses.Select(c => new CourseDto
        {
            CourseId = c.CourseId,
            CourseName = c.CourseName,
            CourseCode = c.CourseCode,
            LecturerId = c.LecturerId,
            EnrolledStudentsCount = c.Enrollments.Count
        });
    }

    public async Task<IEnumerable<ClassCourseDto>> GetAssignedClassCoursesAsync(int lecturerPersonId)
    {
        var classCourses = await _classRepository.GetClassCoursesByLecturerAsync(lecturerPersonId);

        return classCourses.Select(cc => new ClassCourseDto
        {
            ClassCourseId = cc.ClassCourseId,
            ClassId = cc.ClassId,
            ClassCode = cc.Class.ClassCode,
            CourseId = cc.CourseId,
            CourseCode = cc.Course.CourseCode,
            CourseName = cc.Course.CourseName,
            Semester = cc.Semester,
            SemesterId = cc.Class.SemesterId,
            TermName = cc.Class.Semester == null ? null : $"{cc.Class.Semester.SemesterName} {cc.Class.Semester.AcademicYear}",
            LecturerId = cc.LecturerId,
            LecturerName = cc.Lecturer?.FullName,
            EnrolledStudentsCount = cc.Class.ClassStudents.Count
        });
    }

    public async Task<IEnumerable<EnrollmentDto>> GetStudentsInClassCourseAsync(
        int lecturerPersonId, string classCode, int courseId, string semester)
    {
        var cls = await _classRepository.GetClassByCodeAsync(classCode);
        if (cls == null)
            throw new KeyNotFoundException($"Class with code {classCode} was not found.");

        var classCourse = await _classRepository.GetClassCourseAsync(cls.ClassId, courseId, semester);
        if (classCourse == null || classCourse.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not assigned to teach this course to this class.");

        var enrollments = await _enrollmentRepository.GetByCourseIdAsync(courseId);
        var classEnrollments = enrollments.Where(e => e.ClassName == classCode && e.Semester == semester);

        return classEnrollments.Select(e =>
        {
            var singleRecord = e.AcademicRecords.FirstOrDefault();
            return new EnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                StudentId = e.StudentId,
                StudentName = e.Student?.FullName ?? string.Empty,
                StudentNumber = e.Student?.StudentNumber ?? string.Empty,
                StudentEmail = e.Student?.Email ?? string.Empty,
                CourseId = e.CourseId,
                CourseName = classCourse.Course?.CourseName ?? string.Empty,
                CourseCode = classCourse.Course?.CourseCode ?? string.Empty,
                ClassName = e.ClassName,
                Semester = e.Semester,
                EnrollmentDate = e.EnrollmentDate,
                FinalGrade = singleRecord?.Grade,
                Comment = singleRecord?.Comment,
                Status = singleRecord != null
                    ? (singleRecord.Grade.HasValue ? (singleRecord.Grade >= 5.0m ? "Passed" : "Not Passed") : "Studying")
                    : "Studying"
            };
        });
    }

    public async Task<IEnumerable<EnrollmentDto>> GetStudentsInCourseAsync(int lecturerPersonId, int courseId)
    {
        var course = await _courseRepository.GetByIdAsync(courseId);
        if (course == null || course.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not authorized to view this course information.");

        var enrollments = await _enrollmentRepository.GetByCourseIdAsync(courseId);

        return enrollments.Select(e =>
        {
            var singleRecord = e.AcademicRecords.FirstOrDefault();
            return new EnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                StudentId = e.StudentId,
                StudentName = e.Student?.FullName ?? string.Empty,
                StudentNumber = e.Student?.StudentNumber ?? string.Empty,
                StudentEmail = e.Student?.Email ?? string.Empty,
                CourseId = e.CourseId,
                CourseName = course.CourseName,
                CourseCode = course.CourseCode,
                ClassName = e.ClassName,
                Semester = e.Semester,
                EnrollmentDate = e.EnrollmentDate,
                FinalGrade = singleRecord?.Grade,
                Comment = singleRecord?.Comment,
                Status = singleRecord != null
                    ? (singleRecord.Grade.HasValue ? (singleRecord.Grade >= 5.0m ? "Passed" : "Not Passed") : "Studying")
                    : "Studying"
            };
        });
    }

    public async Task<EnrollmentDto> SubmitStudentGradeAsync(int lecturerPersonId, SubmitGradeDto dto)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(dto.EnrollmentId)
            ?? throw new KeyNotFoundException($"Enrollment with ID {dto.EnrollmentId} was not found.");

        if (enrollment.Course.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not authorized to enter grades for this course.");

        if (dto.Grade.HasValue && (dto.Grade < 0 || dto.Grade > 10))
            throw new ArgumentException("The grade must be between 0.0 and 10.0.");

        var status = dto.Grade.HasValue 
            ? (dto.Grade >= 5.0m ? "Passed" : "Not Passed") 
            : "Studying";

        var record = enrollment.AcademicRecords.FirstOrDefault();
        if (record == null)
        {
            record = new AcademicRecord
            {
                EnrollmentId = enrollment.EnrollmentId,
                AssessmentName = "Final",
                Grade = dto.Grade,
                Comment = dto.Comment?.Trim(),
                Result = status
            };
            await _academicRecordRepository.AddAsync(record);
        }
        else
        {
            record.AssessmentName = "Final";
            record.Grade = dto.Grade;
            record.Comment = dto.Comment?.Trim();
            record.Result = status;
            await _academicRecordRepository.UpdateAsync(record);
        }

        return new EnrollmentDto
        {
            EnrollmentId = enrollment.EnrollmentId,
            StudentId = enrollment.StudentId,
            StudentName = enrollment.Student?.FullName ?? string.Empty,
            StudentNumber = enrollment.Student?.StudentNumber ?? string.Empty,
            StudentEmail = enrollment.Student?.Email ?? string.Empty,
            CourseId = enrollment.CourseId,
            CourseName = enrollment.Course?.CourseName ?? string.Empty,
            CourseCode = enrollment.Course?.CourseCode ?? string.Empty,
            ClassName = enrollment.ClassName,
            Semester = enrollment.Semester,
            EnrollmentDate = enrollment.EnrollmentDate,
            FinalGrade = record.Grade,
            Comment = record.Comment,
            Status = record.Result
        };
    }

    public async Task<AcademicRecordDto> RecordAssessmentGradeAsync(int lecturerPersonId, CreateAcademicRecordDto dto)
    {
        var enrollment = await _enrollmentRepository.GetByIdAsync(dto.EnrollmentId)
            ?? throw new KeyNotFoundException($"Enrollment with ID {dto.EnrollmentId} was not found.");

        if (enrollment.Course.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not authorized to enter grades for this course.");

        if (dto.Grade < 0 || dto.Grade > 10)
            throw new ArgumentException("The grade must be between 0 and 10.");

        var record = new AcademicRecord
        {
            EnrollmentId = dto.EnrollmentId,
            AssessmentName = dto.AssessmentName.Trim(),
            Grade = dto.Grade,
            Result = string.IsNullOrWhiteSpace(dto.Result)
                ? (dto.Grade >= 5.0m ? "Passed" : "Not Passed")
                : dto.Result.Trim()
        };

        await _academicRecordRepository.AddAsync(record);

        return new AcademicRecordDto
        {
            RecordId = record.RecordId,
            EnrollmentId = record.EnrollmentId,
            AssessmentName = record.AssessmentName,
            Grade = record.Grade,
            Result = record.Result
        };
    }

    public async Task<AcademicRecordDto> UpdateAcademicRecordAsync(int lecturerPersonId, int recordId, UpdateAcademicRecordDto dto)
    {
        var record = await _academicRecordRepository.GetByIdAsync(recordId)
            ?? throw new KeyNotFoundException($"Grade record with ID {recordId} was not found.");

        if (record.Enrollment.Course.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not authorized to update grades for this course.");

        if (dto.Grade < 0 || dto.Grade > 10)
            throw new ArgumentException("The grade must be between 0 and 10.");

        record.AssessmentName = dto.AssessmentName.Trim();
        record.Grade = dto.Grade;
        record.Result = string.IsNullOrWhiteSpace(dto.Result)
            ? (dto.Grade >= 5.0m ? "Passed" : "Not Passed")
            : dto.Result.Trim();

        await _academicRecordRepository.UpdateAsync(record);

        return new AcademicRecordDto
        {
            RecordId = record.RecordId,
            EnrollmentId = record.EnrollmentId,
            AssessmentName = record.AssessmentName,
            Grade = record.Grade,
            Result = record.Result
        };
    }

    public async Task<bool> DeleteAcademicRecordAsync(int lecturerPersonId, int recordId)
    {
        var record = await _academicRecordRepository.GetByIdAsync(recordId);

        if (record == null) return false;

        if (record.Enrollment.Course.LecturerId != lecturerPersonId)
            throw new UnauthorizedAccessException("You are not authorized to delete grades for this course.");

        await _academicRecordRepository.DeleteAsync(record);
        return true;
    }
}
