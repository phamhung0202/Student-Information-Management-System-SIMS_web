using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Application.Utils;
using SIMS.Application.Validators;
using SIMS.Core.Constants;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using Xunit;

namespace SIMS.Tests.UnitTests;

public class AdminServiceTests
{
    private readonly Mock<IStudentRepository> _mockStudentRepo;
    private readonly Mock<ICourseRepository> _mockCourseRepo;
    private readonly Mock<ILecturerRepository> _mockLecturerRepo;
    private readonly Mock<IEnrollmentRepository> _mockEnrollmentRepo;
    private readonly Mock<ISemesterRepository> _mockSemesterRepo;
    private readonly Mock<IClassRepository> _mockClassRepo;
    private readonly Mock<IUserAccountRepository> _mockUserAccountRepo;
    private readonly Mock<IPasswordHasherService> _mockPasswordHasher;
    private readonly Mock<IDashboardRepository> _mockDashboardRepo;
    private readonly StudentValidator _studentValidator;
    private readonly CourseValidator _courseValidator;
    private readonly LecturerValidator _lecturerValidator;
    private readonly EnrollmentValidator _enrollmentValidator;
    private readonly SemesterValidator _semesterValidator;
    private readonly AdminService _adminService;

    public AdminServiceTests()
    {
        _mockStudentRepo = new Mock<IStudentRepository>();
        _mockCourseRepo = new Mock<ICourseRepository>();
        _mockLecturerRepo = new Mock<ILecturerRepository>();
        _mockEnrollmentRepo = new Mock<IEnrollmentRepository>();
        _mockSemesterRepo = new Mock<ISemesterRepository>();
        _mockClassRepo = new Mock<IClassRepository>();
        _mockUserAccountRepo = new Mock<IUserAccountRepository>();
        _mockPasswordHasher = new Mock<IPasswordHasherService>();
        _mockPasswordHasher.Setup(p => p.HashPassword(It.IsAny<UserAccount>(), It.IsAny<string>())).Returns("dummy_hash");
        _mockDashboardRepo = new Mock<IDashboardRepository>();

        _studentValidator = new StudentValidator();
        _courseValidator = new CourseValidator();
        _lecturerValidator = new LecturerValidator();
        _enrollmentValidator = new EnrollmentValidator();
        _semesterValidator = new SemesterValidator();

        _adminService = new AdminService(
            _mockStudentRepo.Object,
            _mockCourseRepo.Object,
            _mockLecturerRepo.Object,
            _mockEnrollmentRepo.Object,
            _mockSemesterRepo.Object,
            _mockClassRepo.Object,
            _mockUserAccountRepo.Object,
            _mockPasswordHasher.Object,
            _mockDashboardRepo.Object,
            _studentValidator,
            _courseValidator,
            _lecturerValidator,
            _enrollmentValidator,
            _semesterValidator);
    }

    [Fact]
    public async Task RegisterStudentAsync_AutoGen_GeneratesBSCodeAndEmailAndCredentials()
    {
        // Arrange
        var dto = new CreateStudentDto
        {
            FullName = "Phạm Hùng",
            AcademicProgram = StandardMajors.SoftwareEngineering
            // StudentNumber and Email left blank to test auto-generation
        };

        _mockStudentRepo.Setup(r => r.GetMaxStudentNumberAsync("BS")).ReturnsAsync("BS0005");
        _mockStudentRepo.Setup(r => r.StudentNumberExistsAsync("BS0006", null)).ReturnsAsync(false);
        _mockStudentRepo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null)).ReturnsAsync(false);
        _mockStudentRepo.Setup(r => r.AddAsync(It.IsAny<Student>())).Returns(Task.CompletedTask);
        _mockUserAccountRepo.Setup(r => r.UsernameExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _mockUserAccountRepo.Setup(r => r.AddAsync(It.IsAny<UserAccount>())).Returns(Task.CompletedTask);

        // Act
        var result = await _adminService.RegisterStudentAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Phạm Hùng", result.FullName);
        Assert.Equal("BS0006", result.StudentNumber);
        Assert.Equal("hungpbs0006@btec.edu.vn", result.Email);
        Assert.Equal("hungpbs0006@btec.edu.vn", result.Username);
        Assert.Equal("BS0006", result.GeneratedPassword);
        _mockStudentRepo.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Once);
        _mockUserAccountRepo.Verify(r => r.AddAsync(It.IsAny<UserAccount>()), Times.Once);
    }

    [Fact]
    public async Task CreateLecturerAsync_AutoGen_GeneratesLECCodeAndEmailAndCredentials()
    {
        // Arrange
        var dto = new CreateLecturerDto
        {
            FullName = "Nguyễn Văn B",
            Department = StandardMajors.GraphicDesign
        };

        _mockLecturerRepo.Setup(r => r.GetMaxStaffNumberAsync("LEC")).ReturnsAsync("LEC0010");
        _mockLecturerRepo.Setup(r => r.StaffNumberExistsAsync("LEC0011", null)).ReturnsAsync(false);
        _mockLecturerRepo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null)).ReturnsAsync(false);
        _mockLecturerRepo.Setup(r => r.AddAsync(It.IsAny<Lecturer>())).Returns(Task.CompletedTask);
        _mockUserAccountRepo.Setup(r => r.UsernameExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _mockUserAccountRepo.Setup(r => r.AddAsync(It.IsAny<UserAccount>())).Returns(Task.CompletedTask);

        // Act
        var result = await _adminService.CreateLecturerAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Nguyễn Văn B", result.FullName);
        Assert.Equal("LEC0011", result.StaffNumber);
        Assert.Equal("bnlec0011@btec.edu.vn", result.Email);
        Assert.Equal("bnlec0011@btec.edu.vn", result.Username);
        Assert.Equal("LEC0011", result.GeneratedPassword);
        _mockLecturerRepo.Verify(r => r.AddAsync(It.IsAny<Lecturer>()), Times.Once);
        _mockUserAccountRepo.Verify(r => r.AddAsync(It.IsAny<UserAccount>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStudentAsync_IgnoresChangesToStudentNumberAndEmail()
    {
        var student = new Student
        {
            PersonId = 12,
            FullName = "Original Student",
            StudentNumber = "BS0012",
            Email = "original@student.example",
            AcademicProgram = StandardMajors.SoftwareEngineering
        };
        _mockStudentRepo.Setup(repository => repository.GetByIdAsync(student.PersonId)).ReturnsAsync(student);
        _mockStudentRepo.Setup(repository => repository.UpdateAsync(It.IsAny<Student>())).Returns(Task.CompletedTask);

        var result = await _adminService.UpdateStudentAsync(student.PersonId, new UpdateStudentDto
        {
            FullName = "Updated Student",
            StudentNumber = "BS9999",
            Email = "changed@student.example",
            AcademicProgram = StandardMajors.GraphicDesign
        });

        Assert.Equal("Updated Student", result.FullName);
        Assert.Equal("BS0012", result.StudentNumber);
        Assert.Equal("original@student.example", result.Email);
        Assert.Equal(StandardMajors.GraphicDesign, student.AcademicProgram);
    }

    [Fact]
    public async Task UpdateLecturerAsync_IgnoresChangesToStaffNumberAndEmail()
    {
        var lecturer = new Lecturer
        {
            PersonId = 8,
            FullName = "Original Lecturer",
            StaffNumber = "LEC0008",
            Email = "original@lecturer.example",
            Department = StandardMajors.SoftwareEngineering
        };
        _mockLecturerRepo.Setup(repository => repository.GetByIdAsync(lecturer.PersonId)).ReturnsAsync(lecturer);
        _mockLecturerRepo.Setup(repository => repository.UpdateAsync(It.IsAny<Lecturer>())).Returns(Task.CompletedTask);

        var result = await _adminService.UpdateLecturerAsync(lecturer.PersonId, new UpdateLecturerDto
        {
            FullName = "Updated Lecturer",
            StaffNumber = "LEC9999",
            Email = "changed@lecturer.example",
            Department = StandardMajors.GraphicDesign
        });

        Assert.Equal("Updated Lecturer", result.FullName);
        Assert.Equal("LEC0008", result.StaffNumber);
        Assert.Equal("original@lecturer.example", result.Email);
        Assert.Equal(StandardMajors.GraphicDesign, lecturer.Department);
    }

    [Theory]
    [InlineData("Software Engineering", "SE", "01", "SE0101")]
    [InlineData("Semiconductor Technology", "SCT", "01", "SCT0101")]
    [InlineData("Business Administration", "BA", "02", "BA0201")]
    [InlineData("Marketing", "MKT", "01", "MKT0101")]
    [InlineData("Graphic Design", "GD", "03", "GD0301")]
    public async Task CreateClassAsync_StandardMajors_GeneratesSequentialClassCode(string major, string expectedPrefix, string cohortCode, string expectedClassCode)
    {
        // Arrange
        var dto = new CreateClassDto
        {
            Major = major,
            CohortCode = cohortCode
        };

        _mockClassRepo.Setup(r => r.GenerateNextClassCodeAsync(major, cohortCode))
            .ReturnsAsync(expectedClassCode);
        _mockClassRepo.Setup(r => r.AddClassAsync(It.IsAny<ClassEntity>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _adminService.CreateClassAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedClassCode, result.ClassCode);
        Assert.Equal(major, result.Major);
        Assert.Equal(cohortCode, result.CohortCode);
        Assert.StartsWith(expectedPrefix, result.ClassCode);
    }

    [Fact]
    public async Task CreateClassAsync_InvalidMajor_ThrowsArgumentException()
    {
        // Arrange
        var dto = new CreateClassDto
        {
            Major = "Invalid Major Non-Standard",
            CohortCode = "01"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _adminService.CreateClassAsync(dto));
        Assert.Contains("Invalid major", ex.Message);
    }

    [Fact]
    public async Task CreateCohortAsync_Valid_ReturnsNewCohort()
    {
        // Arrange
        var dto = new CreateCohortDto { CohortCode = "01", CohortName = "Cohort 01" };
        _mockClassRepo.Setup(r => r.GetCohortByCodeAsync("01")).ReturnsAsync((Cohort?)null);
        _mockClassRepo.Setup(r => r.AddCohortAsync(It.IsAny<Cohort>())).Returns(Task.CompletedTask);

        // Act
        var result = await _adminService.CreateCohortAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("01", result.CohortCode);
        Assert.Equal("Cohort 01", result.CohortName);
    }

    [Fact]
    public async Task CreateSemesterAsync_ValidSemesterWithYear_CreatesSuccessfully()
    {
        // Arrange
        var dto = new CreateSemesterDto
        {
            SemesterName = "Spring",
            AcademicYear = "2025-2026",
            StartDate = new DateTime(2026, 1, 15),
            EndDate = new DateTime(2026, 5, 30)
        };
        _mockSemesterRepo.Setup(r => r.AddAsync(It.IsAny<Semester>())).Returns(Task.CompletedTask);

        // Act
        var result = await _adminService.CreateSemesterAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Spring", result.SemesterName);
        Assert.Equal("2025-2026", result.AcademicYear);
        _mockSemesterRepo.Verify(r => r.AddAsync(It.IsAny<Semester>()), Times.Once);
    }

    [Fact]
    public async Task AssignClassCourseAsync_MatchingMajorLecturer_AssignsSuccessfully()
    {
        // Arrange
        int classId = 1;
        int courseId = 10;
        int lecturerId = 100;
        var semester = "Spring 2026";

        var classEntity = new ClassEntity
        {
            ClassId = classId,
            ClassCode = "SE0101",
            Major = StandardMajors.SoftwareEngineering,
            CohortCode = "01",
            ClassStudents = new List<ClassStudent>()
        };

        var course = new Course
        {
            CourseId = courseId,
            CourseCode = "PRO101",
            CourseName = "Programming Fundamentals",
            Major = StandardMajors.SoftwareEngineering
        };

        _mockClassRepo.Setup(r => r.GetClassByIdAsync(classId)).ReturnsAsync(classEntity);
        _mockCourseRepo.Setup(r => r.GetByIdAsync(courseId)).ReturnsAsync(course);
        _mockClassRepo.Setup(r => r.GetClassCourseAsync(classId, courseId, semester)).ReturnsAsync((ClassCourse?)null);
        _mockClassRepo.Setup(r => r.AddClassCourseAsync(It.IsAny<ClassCourse>())).Returns(Task.CompletedTask);
        _mockCourseRepo.Setup(r => r.UpdateAsync(It.IsAny<Course>())).Returns(Task.CompletedTask);
        _mockClassRepo.Setup(r => r.GetClassStudentsAsync(classId)).ReturnsAsync(new List<ClassStudent>());

        var dto = new AssignClassCourseDto
        {
            CourseId = courseId,
            Semester = semester,
            LecturerId = lecturerId
        };

        // Act
        var result = await _adminService.AssignClassCourseAsync(classId, dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(courseId, result.CourseId);
        Assert.Equal("SE0101", result.ClassCode);
        Assert.Equal(lecturerId, result.LecturerId);
        _mockClassRepo.Verify(r => r.AddClassCourseAsync(It.IsAny<ClassCourse>()), Times.Once);
    }

    [Fact]
    public async Task AssignClassCourseAsync_DuplicateCourseInSameSemester_ThrowsInvalidOperationException()
    {
        // Arrange
        int classId = 1;
        int courseId = 10;
        var semester = "Spring 2026";

        var classEntity = new ClassEntity
        {
            ClassId = classId,
            ClassCode = "SE0101",
            Major = StandardMajors.SoftwareEngineering
        };

        var course = new Course
        {
            CourseId = courseId,
            CourseCode = "PRO101",
            CourseName = "Programming Fundamentals"
        };

        var existingClassCourse = new ClassCourse
        {
            ClassId = classId,
            CourseId = courseId,
            Semester = semester
        };

        _mockClassRepo.Setup(r => r.GetClassByIdAsync(classId)).ReturnsAsync(classEntity);
        _mockCourseRepo.Setup(r => r.GetByIdAsync(courseId)).ReturnsAsync(course);
        _mockClassRepo.Setup(r => r.GetClassCourseAsync(classId, courseId, semester)).ReturnsAsync(existingClassCourse);

        var dto = new AssignClassCourseDto
        {
            CourseId = courseId,
            Semester = semester
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _adminService.AssignClassCourseAsync(classId, dto));
        Assert.Contains("is already assigned to this class", ex.Message);
    }
}
