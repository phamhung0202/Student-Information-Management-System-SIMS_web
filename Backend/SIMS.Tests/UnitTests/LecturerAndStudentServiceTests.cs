using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using Xunit;

namespace SIMS.Tests.UnitTests;

public class LecturerAndStudentServiceTests
{
    private readonly Mock<ICourseRepository> _mockCourseRepo;
    private readonly Mock<ILecturerRepository> _mockLecturerRepo;
    private readonly Mock<IEnrollmentRepository> _mockEnrollmentRepo;
    private readonly Mock<IAcademicRecordRepository> _mockAcademicRecordRepo;
    private readonly Mock<IClassRepository> _mockClassRepo;
    private readonly Mock<IStudentRepository> _mockStudentRepo;

    private readonly LecturerService _lecturerService;
    private readonly StudentService _studentService;

    public LecturerAndStudentServiceTests()
    {
        _mockCourseRepo = new Mock<ICourseRepository>();
        _mockLecturerRepo = new Mock<ILecturerRepository>();
        _mockEnrollmentRepo = new Mock<IEnrollmentRepository>();
        _mockAcademicRecordRepo = new Mock<IAcademicRecordRepository>();
        _mockClassRepo = new Mock<IClassRepository>();
        _mockStudentRepo = new Mock<IStudentRepository>();

        _lecturerService = new LecturerService(
            _mockCourseRepo.Object,
            _mockLecturerRepo.Object,
            _mockEnrollmentRepo.Object,
            _mockAcademicRecordRepo.Object,
            _mockClassRepo.Object
        );

        _studentService = new StudentService(
            _mockStudentRepo.Object,
            _mockEnrollmentRepo.Object,
            _mockClassRepo.Object
        );
    }

    [Theory]
    [InlineData(8.5, "Passed")]
    [InlineData(5.0, "Passed")]
    [InlineData(4.9, "Not Passed")]
    [InlineData(0.0, "Not Passed")]
    [InlineData(10.0, "Passed")]
    public async Task SubmitStudentGradeAsync_ValidScore_UpdatesGradeAndComputesStatus(decimal grade, string expectedStatus)
    {
        // Arrange
        int lecturerId = 10;
        int enrollmentId = 100;

        var enrollment = new Enrollment
        {
            EnrollmentId = enrollmentId,
            StudentId = 1,
            CourseId = 5,
            ClassName = "SE0101",
            Semester = "Spring",
            Course = new Course { CourseId = 5, LecturerId = lecturerId, CourseName = "C# Programming", CourseCode = "CS101" },
            Student = new Student { PersonId = 1, FullName = "Le Van C", StudentNumber = "BS0001", Email = "cle@btec.edu.vn" },
            AcademicRecords = new List<AcademicRecord>()
        };

        _mockEnrollmentRepo.Setup(r => r.GetByIdAsync(enrollmentId)).ReturnsAsync(enrollment);
        _mockAcademicRecordRepo.Setup(r => r.AddAsync(It.IsAny<AcademicRecord>())).Returns(Task.CompletedTask);

        var dto = new SubmitGradeDto
        {
            EnrollmentId = enrollmentId,
            Grade = grade,
            Comment = "Good effort"
        };

        // Act
        var result = await _lecturerService.SubmitStudentGradeAsync(lecturerId, dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(grade, result.FinalGrade);
        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal("Good effort", result.Comment);
        _mockAcademicRecordRepo.Verify(r => r.AddAsync(It.Is<AcademicRecord>(a => a.Grade == grade && a.Result == expectedStatus)), Times.Once);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(-5.0)]
    [InlineData(10.1)]
    [InlineData(15.0)]
    public async Task SubmitStudentGradeAsync_OutOfRangeScore_ThrowsArgumentException(decimal invalidGrade)
    {
        // Arrange
        int lecturerId = 10;
        int enrollmentId = 100;

        var enrollment = new Enrollment
        {
            EnrollmentId = enrollmentId,
            StudentId = 1,
            CourseId = 5,
            Course = new Course { CourseId = 5, LecturerId = lecturerId },
            Student = new Student { PersonId = 1, FullName = "Le Van C" }
        };

        _mockEnrollmentRepo.Setup(r => r.GetByIdAsync(enrollmentId)).ReturnsAsync(enrollment);

        var dto = new SubmitGradeDto
        {
            EnrollmentId = enrollmentId,
            Grade = invalidGrade
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _lecturerService.SubmitStudentGradeAsync(lecturerId, dto));
        Assert.Contains("between 0.0 and 10.0", ex.Message);
    }

    [Fact]
    public async Task SubmitStudentGradeAsync_UnauthorizedLecturer_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        int currentLecturerId = 10;
        int differentCourseLecturerId = 99;
        int enrollmentId = 100;

        var enrollment = new Enrollment
        {
            EnrollmentId = enrollmentId,
            StudentId = 1,
            CourseId = 5,
            Course = new Course { CourseId = 5, LecturerId = differentCourseLecturerId }
        };

        _mockEnrollmentRepo.Setup(r => r.GetByIdAsync(enrollmentId)).ReturnsAsync(enrollment);

        var dto = new SubmitGradeDto
        {
            EnrollmentId = enrollmentId,
            Grade = 8.0m
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _lecturerService.SubmitStudentGradeAsync(currentLecturerId, dto));
        Assert.Contains("not authorized to enter grades", ex.Message);
    }

    [Fact]
    public async Task GetEnrolledCoursesAsync_StudentPortal_ReturnsCoursesWithGradesAndStatus()
    {
        // Arrange
        int studentId = 1;
        var enrollments = new List<Enrollment>
        {
            new()
            {
                EnrollmentId = 101,
                StudentId = studentId,
                CourseId = 1,
                ClassName = "SE0101",
                Semester = "Spring 2026",
                Course = new Course { CourseId = 1, CourseCode = "PRG101", CourseName = "Programming 1", Lecturer = new Lecturer { FullName = "Dr. Smith" } },
                Student = new Student { PersonId = studentId, FullName = "Nguyen Van A", StudentNumber = "BS0001", Email = "anguyen@btec.edu.vn" },
                AcademicRecords = new List<AcademicRecord>
                {
                    new() { RecordId = 1, AssessmentName = "Final", Grade = 7.5m, Comment = "Good job", Result = "Passed" }
                }
            },
            new()
            {
                EnrollmentId = 102,
                StudentId = studentId,
                CourseId = 2,
                ClassName = "SE0101",
                Semester = "Spring",
                Course = new Course { CourseId = 2, CourseCode = "DB101", CourseName = "Database Systems" },
                Student = new Student { PersonId = studentId, FullName = "Nguyen Van A", StudentNumber = "BS0001", Email = "anguyen@btec.edu.vn" },
                AcademicRecords = new List<AcademicRecord>()
            }
        };

        _mockEnrollmentRepo.Setup(r => r.GetByStudentIdAsync(studentId)).ReturnsAsync(enrollments);
        _mockClassRepo.Setup(r => r.GetClassByCodeAsync("SE0101")).ReturnsAsync(new ClassEntity
        {
            ClassId = 1,
            ClassCode = "SE0101",
            Semester = new Semester { SemesterName = "Spring", AcademicYear = "2026" }
        });

        // Act
        var results = (await _studentService.GetEnrolledCoursesAsync(studentId)).ToList();

        // Assert
        Assert.Equal(2, results.Count);
        var graded = results.First(r => r.EnrollmentId == 101);
        Assert.Equal(7.5m, graded.FinalGrade);
        Assert.Equal("Passed", graded.Status);
        Assert.Equal("Dr. Smith", graded.LecturerName);
        Assert.Equal("Spring 2026", graded.AcademicTerm);

        var studying = results.First(r => r.EnrollmentId == 102);
        Assert.Null(studying.FinalGrade);
        Assert.Equal("Studying", studying.Status);
        Assert.Equal("Spring 2026", studying.AcademicTerm);
    }
}
