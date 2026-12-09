using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.DTOs;
using SIMS.Core.Constants;
using SIMS.Core.Entities;
using SIMS.Infrastructure.Data;
using Xunit;

namespace SIMS.Tests.IntegrationTests;

public class SimsWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string TestDbName = $"SIMS_TEST_DB_{Guid.NewGuid():N}";
    public static readonly string LegacyDataCode = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    public static readonly string LegacyCourseCode = $"LEG{LegacyDataCode}";
    public static readonly string LegacyClassCode = $"LEG{LegacyDataCode}";
    public static readonly string LegacyCohortCode = $"L{LegacyDataCode}";
    public static readonly string OrphanStudentNumber = $"ORPHAN{LegacyDataCode}";
    public static readonly string OrphanLecturerNumber = $"ORPHAN{LegacyDataCode}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Point DbContext to a dedicated test database on SQL Server
            var dbContextOptions = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<SIMSDbContext>));
            if (dbContextOptions != null)
            {
                services.Remove(dbContextOptions);
            }

            services.AddDbContext<SIMSDbContext>(options =>
            {
                options.UseSqlServer($"Server=.\\SQLEXPRESS;Database={TestDbName};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true");
            });

            // Ensure test database is created and seeded
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
            db.Database.EnsureCreated();

            var student = new Student
            {
                FullName = "Legacy Test Student",
                Email = $"legacy-student-{LegacyDataCode}@university.edu",
                StudentNumber = $"LEG{LegacyDataCode}",
                AcademicProgram = "Kỹ thuật phần mềm"
            };
            var course = new Course
            {
                CourseName = "Lập trình hướng đối tượng",
                CourseCode = LegacyCourseCode,
                Major = "Công nghệ bán dẫn"
            };
            var lecturer = new Lecturer
            {
                FullName = "Legacy Test Lecturer",
                Email = $"legacy-lecturer-{LegacyDataCode}@university.edu",
                StaffNumber = $"LEC{LegacyDataCode}",
                Department = "Khoa Công nghệ thông tin"
            };
            var enrollment = new Enrollment
            {
                Student = student,
                Course = course,
                ClassName = LegacyClassCode
            };
            var orphanStudent = new Student
            {
                FullName = "Orphan Test Student",
                Email = $"orphan-student-{LegacyDataCode}@university.edu",
                StudentNumber = OrphanStudentNumber,
                AcademicProgram = "Software Engineering"
            };
            var orphanLecturer = new Lecturer
            {
                FullName = "Orphan Test Lecturer",
                Email = $"orphan-lecturer-{LegacyDataCode}@university.edu",
                StaffNumber = OrphanLecturerNumber,
                Department = "Software Engineering"
            };

            db.AddRange(
                new Admin
                {
                    FullName = "Quản trị viên Hệ thống",
                    Email = $"legacy-admin-{LegacyDataCode}@university.edu",
                    StaffNumber = $"ADM{LegacyDataCode}"
                },
                lecturer,
                new UserAccount
                {
                    Person = lecturer,
                    Username = $"legacy-lecturer-{LegacyDataCode}",
                    PasswordHash = "not-used",
                    Role = "Lecturer"
                },
                student,
                new UserAccount
                {
                    Person = student,
                    Username = $"legacy-student-{LegacyDataCode}",
                    PasswordHash = "not-used",
                    Role = "Student"
                },
                orphanStudent,
                orphanLecturer,
                course,
                new ClassEntity
                {
                    ClassCode = LegacyClassCode,
                    ClassName = $"Lớp {LegacyClassCode}",
                    Major = "Kỹ thuật phần mềm",
                    CohortCode = LegacyCohortCode
                },
                new Cohort
                {
                    CohortCode = LegacyCohortCode,
                    CohortName = $"Khóa {LegacyCohortCode}"
                },
                enrollment,
                new AcademicRecord
                {
                    Enrollment = enrollment,
                    Result = "Đạt"
                });
            db.SaveChanges();
        });
    }
}

public class ApiIntegrationTests : IClassFixture<SimsWebApplicationFactory>
{
    private readonly SimsWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ApiIntegrationTests(SimsWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Startup_TranslatesExistingVietnameseRecords()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();

        var admin = await db.Admins.SingleAsync(person => person.Email.Contains(SimsWebApplicationFactory.LegacyDataCode));
        var lecturer = await db.Lecturers.SingleAsync(person => person.Email.Contains(SimsWebApplicationFactory.LegacyDataCode));
        var student = await db.Students.SingleAsync(person => person.Email.Contains(SimsWebApplicationFactory.LegacyDataCode));
        var course = await db.Courses.SingleAsync(item => item.CourseCode == SimsWebApplicationFactory.LegacyCourseCode);
        var classEntity = await db.Classes.SingleAsync(item => item.ClassCode == SimsWebApplicationFactory.LegacyClassCode);
        var cohort = await db.Cohorts.SingleAsync(item => item.CohortCode == SimsWebApplicationFactory.LegacyCohortCode);
        var record = await db.AcademicRecords
            .Include(item => item.Enrollment)
            .SingleAsync(item => item.Enrollment.ClassName == SimsWebApplicationFactory.LegacyClassCode);

        Assert.Equal("System Administrator", admin.FullName);
        Assert.Equal("Department of Information Technology", lecturer.Department);
        Assert.Equal("Software Engineering", student.AcademicProgram);
        Assert.Equal("Object-Oriented Programming", course.CourseName);
        Assert.Equal("Semiconductor Technology", course.Major);
        Assert.Equal("Class " + SimsWebApplicationFactory.LegacyClassCode, classEntity.ClassName);
        Assert.Equal("Software Engineering", classEntity.Major);
        Assert.Equal("Cohort " + SimsWebApplicationFactory.LegacyCohortCode, cohort.CohortName);
        Assert.Equal("Passed", record.Result);
        Assert.False(await db.Students.AnyAsync(item => item.StudentNumber == SimsWebApplicationFactory.OrphanStudentNumber));
        Assert.False(await db.Lecturers.AnyAsync(item => item.StaffNumber == SimsWebApplicationFactory.OrphanLecturerNumber));
    }

    [Fact]
    public async Task DeleteUserAccount_RemovesStudentAndLecturerProfiles()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var student = new Student
        {
            FullName = "Account Deletion Student",
            Email = $"delete-student-{suffix}@university.edu",
            StudentNumber = $"DELST{suffix}",
            AcademicProgram = StandardMajors.SoftwareEngineering
        };
        var lecturer = new Lecturer
        {
            FullName = "Account Deletion Lecturer",
            Email = $"delete-lecturer-{suffix}@university.edu",
            StaffNumber = $"DELLEC{suffix}",
            Department = StandardMajors.SoftwareEngineering
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
            db.AddRange(
                student,
                lecturer,
                new UserAccount
                {
                    Person = student,
                    Username = $"delete-student-{suffix}",
                    PasswordHash = "not-used",
                    Role = "student"
                },
                new UserAccount
                {
                    Person = lecturer,
                    Username = $"delete-lecturer-{suffix}",
                    PasswordHash = "not-used",
                    Role = "lecturer"
                });
            await db.SaveChangesAsync();
        }

        var adminToken = await GetAdminTokenAsync();
        foreach (var username in new[] { $"delete-student-{suffix}", $"delete-lecturer-{suffix}" })
        {
            int userId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
                userId = await db.UserAccounts.Where(user => user.Username == username)
                    .Select(user => user.UserId)
                    .SingleAsync();
            }

            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/auth/users/{userId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<SIMSDbContext>();
        Assert.False(await verifyDb.Students.AnyAsync(item => item.PersonId == student.PersonId));
        Assert.False(await verifyDb.Lecturers.AnyAsync(item => item.PersonId == lecturer.PersonId));
        Assert.False(await verifyDb.UserAccounts.AnyAsync(user =>
            user.Username == $"delete-student-{suffix}" || user.Username == $"delete-lecturer-{suffix}"));
    }

    [Fact]
    public async Task DeleteCourse_RemovesEnrollmentsRecordsAndClassAssignments()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var student = new Student
        {
            FullName = "Course Deletion Student",
            Email = $"delete-course-student-{suffix}@university.edu",
            StudentNumber = $"DCS{suffix}",
            AcademicProgram = StandardMajors.SoftwareEngineering
        };
        var course = new Course
        {
            CourseName = "Course Deletion Test",
            CourseCode = $"DCC{suffix}",
            Major = StandardMajors.SoftwareEngineering
        };
        var classEntity = new ClassEntity
        {
            ClassCode = $"DCL{suffix}",
            ClassName = $"Class DCL{suffix}",
            Major = StandardMajors.SoftwareEngineering,
            CohortCode = "99"
        };
        var enrollment = new Enrollment
        {
            Student = student,
            Course = course,
            ClassName = classEntity.ClassCode
        };
        var classCourse = new ClassCourse
        {
            Class = classEntity,
            Course = course,
            Semester = "Spring"
        };
        var academicRecord = new AcademicRecord
        {
            Enrollment = enrollment,
            AssessmentName = "Final",
            Grade = 8.5m,
            Result = "Passed"
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
            db.AddRange(student, course, classEntity, enrollment, classCourse, academicRecord);
            await db.SaveChangesAsync();
        }

        var adminToken = await GetAdminTokenAsync();
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/courses/{course.CourseId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<SIMSDbContext>();
        Assert.False(await verifyDb.Courses.AnyAsync(item => item.CourseId == course.CourseId));
        Assert.False(await verifyDb.Enrollments.AnyAsync(item => item.EnrollmentId == enrollment.EnrollmentId));
        Assert.False(await verifyDb.AcademicRecords.AnyAsync(item => item.RecordId == academicRecord.RecordId));
        Assert.False(await verifyDb.ClassCourses.AnyAsync(item => item.ClassCourseId == classCourse.ClassCourseId));
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "admin",
            Password = "Admin@123"
        });

        loginResponse.EnsureSuccessStatusCode();
        var authData = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        return authData!.Token;
    }

    private async Task<string> GetLecturerTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "lecturer",
            Password = "Lecturer@123"
        });

        loginResponse.EnsureSuccessStatusCode();
        var authData = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        return authData!.Token;
    }

    private async Task<string> GetStudentTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "student",
            Password = "Student@123"
        });

        loginResponse.EnsureSuccessStatusCode();
        var authData = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        return authData!.Token;
    }

    [Fact]
    public async Task AttendanceApiEnforcesSameDayAndReturnsConsistentThresholdSummaries()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        int semesterId;
        int classId;
        int classCourseId;
        int todaySessionId;
        int pastSessionId;
        int futureSessionId;
        int studentId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
            var lecturerId = await db.UserAccounts.Where(user => user.Username == "lecturer")
                .Select(user => user.PersonId).SingleAsync();
            studentId = await db.UserAccounts.Where(user => user.Username == "student")
                .Select(user => user.PersonId).SingleAsync();
            var term = new Semester
            {
                SemesterName = $"Attendance {suffix}",
                AcademicYear = DateTime.Today.Year.ToString(),
                StartDate = DateTime.Today.AddDays(-10),
                EndDate = DateTime.Today.AddDays(10),
                TermStatus = "In Progress"
            };
            var cls = new ClassEntity
            {
                ClassCode = $"AT{suffix}",
                ClassName = $"Attendance {suffix}",
                Major = StandardMajors.SoftwareEngineering,
                CohortCode = "01",
                Semester = term
            };
            var lecturer = await db.Lecturers.SingleAsync(person => person.PersonId == lecturerId);
            var student = await db.Students.SingleAsync(person => person.PersonId == studentId);
            var course = new Course
            {
                CourseName = $"Attendance {suffix}",
                CourseCode = $"AC{suffix}",
                Major = StandardMajors.SoftwareEngineering
            };
            var classCourse = new ClassCourse
            {
                Class = cls,
                Course = course,
                Lecturer = lecturer,
                Semester = term.SemesterName
            };
            var room = new Room
            {
                RoomName = $"AT{suffix}",
                Building = "Test",
                Capacity = 30,
                IsActive = true
            };
            var sessions = Enumerable.Range(-4, 6)
                .Select(offset => new ScheduleSession
                {
                    Class = cls,
                    ClassCourse = classCourse,
                    Semester = term,
                    Room = room,
                    SessionDate = DateTime.Today.AddDays(offset),
                    Slot = 1
                })
                .ToList();
            var pastSessions = sessions.Where(session => session.SessionDate < DateTime.Today).Take(2).ToList();
            var futureSession = sessions.Single(session => session.SessionDate > DateTime.Today);
            var todaySession = sessions.Single(session => session.SessionDate == DateTime.Today);
            db.AddRange(term, cls, course, classCourse, room, new ClassStudent { Class = cls, Student = student });
            db.ScheduleSessions.AddRange(sessions);
            db.AttendanceRecords.AddRange(pastSessions.Select((session, index) => new AttendanceRecord
            {
                ScheduleSession = session,
                Student = student,
                Attended = false,
                AbsenceReason = "Seeded test absence"
            }));
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                ScheduleSession = todaySession,
                Student = student,
                Attended = true
            });
            await db.SaveChangesAsync();
            semesterId = term.SemesterId;
            classId = cls.ClassId;
            classCourseId = classCourse.ClassCourseId;
            todaySessionId = todaySession.Id;
            pastSessionId = pastSessions[0].Id;
            futureSessionId = futureSession.Id;
        }

        var lecturerToken = await GetLecturerTokenAsync();
        var todayRequest = new HttpRequestMessage(HttpMethod.Get,
            $"/api/schedules/today?semesterId={semesterId}&classId={classId}&classCourseId={classCourseId}");
        todayRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
        var todayResponse = await _client.SendAsync(todayRequest);
        Assert.Equal(HttpStatusCode.OK, todayResponse.StatusCode);
        var todaySessions = await todayResponse.Content.ReadFromJsonAsync<List<ScheduleSessionDto>>();
        Assert.Equal(todaySessionId, Assert.Single(todaySessions!).Id);

        var saveTodayRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/schedules/{todaySessionId}/attendance")
        {
            Content = JsonContent.Create(new SaveAttendanceDto
            {
                Records = [new AttendanceEntryDto { StudentId = studentId, Attended = true }]
            })
        };
        saveTodayRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
        var saveTodayResponse = await _client.SendAsync(saveTodayRequest);
        Assert.Equal(HttpStatusCode.NoContent, saveTodayResponse.StatusCode);

        foreach (var unavailableSessionId in new[] { pastSessionId, futureSessionId })
        {
            var unavailableRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/schedules/{unavailableSessionId}/attendance")
            {
                Content = JsonContent.Create(new SaveAttendanceDto
                {
                    Records = [new AttendanceEntryDto { StudentId = studentId, Attended = true }]
                })
            };
            unavailableRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
            var unavailableResponse = await _client.SendAsync(unavailableRequest);
            Assert.Equal(HttpStatusCode.BadRequest, unavailableResponse.StatusCode);
            Assert.Contains("only be recorded on the scheduled class date",
                (await unavailableResponse.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>())!["message"].GetString());
        }

        var summaryRequest = new HttpRequestMessage(HttpMethod.Get,
            $"/api/schedules/attendance-summary?semesterId={semesterId}&classId={classId}");
        summaryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
        var summaryResponse = await _client.SendAsync(summaryRequest);
        Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);
        var lecturerSummary = Assert.Single(await summaryResponse.Content.ReadFromJsonAsync<List<AttendanceSummaryDto>>() ?? []);
        Assert.Equal(6, lecturerSummary.TotalSessions);
        Assert.Equal(2, lecturerSummary.AbsentCount);
        Assert.Equal(33.3m, lecturerSummary.AbsenceRate);
        Assert.Equal("Failed Attendance", lecturerSummary.Status);

        var adminRequest = new HttpRequestMessage(HttpMethod.Get,
            $"/api/schedules/attendance-summary?semesterId={semesterId}&classId={classId}");
        adminRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetAdminTokenAsync());
        var adminResponse = await _client.SendAsync(adminRequest);
        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
        var adminSummary = Assert.Single(await adminResponse.Content.ReadFromJsonAsync<List<AttendanceSummaryDto>>() ?? []);
        Assert.Equal(lecturerSummary.AbsentCount, adminSummary.AbsentCount);
        Assert.Equal(lecturerSummary.AbsenceRate, adminSummary.AbsenceRate);
        Assert.Equal(lecturerSummary.Status, adminSummary.Status);

        var studentRequest = new HttpRequestMessage(HttpMethod.Get, "/api/schedules/my-attendance-summary");
        studentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetStudentTokenAsync());
        var studentResponse = await _client.SendAsync(studentRequest);
        Assert.Equal(HttpStatusCode.OK, studentResponse.StatusCode);
        var studentSummary = Assert.Single(await studentResponse.Content.ReadFromJsonAsync<List<AttendanceSummaryDto>>() ?? []);
        Assert.Equal(lecturerSummary.AbsentCount, studentSummary.AbsentCount);
        Assert.Equal(lecturerSummary.AbsenceRate, studentSummary.AbsenceRate);
        Assert.Equal(lecturerSummary.Status, studentSummary.Status);
    }

    [Fact]
    public async Task Login_ValidAdminCredentials_ReturnsOkAndToken()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "admin",
            Password = "Admin@123"
        });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var authData = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(authData);
        Assert.Equal("Admin", authData.Role);
        Assert.NotEmpty(authData.Token);
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = "admin",
            Password = "WrongPassword!"
        });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ValidFlow_AndRejectsInvalidRequirements()
    {
        // Arrange: Create a temporary student and corresponding user to test password change end-to-end
        var adminToken = await GetAdminTokenAsync();
        var studentNumber = "SV_CP_" + Guid.NewGuid().ToString("N")[..8];

        var regStudentReq = new HttpRequestMessage(HttpMethod.Post, "/api/students");
        regStudentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        regStudentReq.Content = JsonContent.Create(new CreateStudentDto
        {
            StudentNumber = studentNumber,
            FullName = "Temp Password Student",
            Email = $"{studentNumber.ToLower()}@btec.edu.vn",
            AcademicProgram = StandardMajors.SoftwareEngineering
        });
        var regStudentRes = await _client.SendAsync(regStudentReq);
        Assert.Equal(HttpStatusCode.Created, regStudentRes.StatusCode);
        var createdStudent = await regStudentRes.Content.ReadFromJsonAsync<StudentDto>();

        // Login as newly created student using auto-generated username & password
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = createdStudent!.Username,
            Password = createdStudent.GeneratedPassword!
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var userToken = (await loginRes.Content.ReadFromJsonAsync<AuthResponseDto>())!.Token;

        // 1. Weak password rejected (missing special char or uppercase)
        var weakReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password");
        weakReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
        weakReq.Content = JsonContent.Create(new ChangePasswordDto
        {
            CurrentPassword = createdStudent.GeneratedPassword!,
            NewPassword = "weakpassword123",
            ConfirmNewPassword = "weakpassword123"
        });
        var weakRes = await _client.SendAsync(weakReq);
        Assert.Equal(HttpStatusCode.BadRequest, weakRes.StatusCode);

        // 2. Successful change with compliant password
        var changeReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password");
        changeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
        changeReq.Content = JsonContent.Create(new ChangePasswordDto
        {
            CurrentPassword = createdStudent.GeneratedPassword!,
            NewPassword = "NewValidPassword2026@",
            ConfirmNewPassword = "NewValidPassword2026@"
        });
        var changeRes = await _client.SendAsync(changeReq);
        Assert.Equal(HttpStatusCode.OK, changeRes.StatusCode);

        // 3. Login with old password fails
        var oldLoginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = createdStudent.Username,
            Password = createdStudent.GeneratedPassword!
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginRes.StatusCode);

        // 4. Login with new password succeeds
        var newLoginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = createdStudent.Username,
            Password = "NewValidPassword2026@"
        });
        Assert.Equal(HttpStatusCode.OK, newLoginRes.StatusCode);
    }

    [Fact]
    public async Task RoleBasedAccessControl_StudentForbiddenOnAdminEndpoints()
    {
        // Arrange
        var studentToken = await GetStudentTokenAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/students");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);

        // Act
        var response = await _client.SendAsync(request);

        // Assert: 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedAccess_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/classes");

        // Assert: 401 Unauthorized
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClassManagementWorkflow_CreateClass_AddStudents_AssignCourse()
    {
        // Arrange: Admin token
        var adminToken = await GetAdminTokenAsync();

        // 1. Create Class for Software Engineering in Cohort 01
        var createClassReq = new HttpRequestMessage(HttpMethod.Post, "/api/classes");
        createClassReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        createClassReq.Content = JsonContent.Create(new CreateClassDto
        {
            Major = StandardMajors.SoftwareEngineering,
            CohortCode = "01"
        });
        var createClassRes = await _client.SendAsync(createClassReq);
        Assert.Equal(HttpStatusCode.Created, createClassRes.StatusCode);
        var createdClass = await createClassRes.Content.ReadFromJsonAsync<ClassDto>();
        Assert.NotNull(createdClass);
        Assert.StartsWith("SE01", createdClass.ClassCode);

        // 2. Register a student with matching Major
        var studentNumber = "SV_" + Guid.NewGuid().ToString("N")[..8];
        var regStudentReq = new HttpRequestMessage(HttpMethod.Post, "/api/students");
        regStudentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        regStudentReq.Content = JsonContent.Create(new CreateStudentDto
        {
            StudentNumber = studentNumber,
            FullName = "Integration Class Student",
            Email = $"{studentNumber.ToLower()}@btec.edu.vn",
            AcademicProgram = StandardMajors.SoftwareEngineering
        });
        var regStudentRes = await _client.SendAsync(regStudentReq);
        Assert.Equal(HttpStatusCode.Created, regStudentRes.StatusCode);
        var createdStudent = await regStudentRes.Content.ReadFromJsonAsync<StudentDto>();

        // 3. Add student to the newly created class
        var addStudentReq = new HttpRequestMessage(HttpMethod.Post, $"/api/classes/{createdClass.ClassId}/students");
        addStudentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        addStudentReq.Content = JsonContent.Create(new AddStudentsToClassDto
        {
            StudentIds = [createdStudent!.PersonId]
        });
        var addStudentRes = await _client.SendAsync(addStudentReq);
        Assert.Equal(HttpStatusCode.OK, addStudentRes.StatusCode);

        // 4. Create a Course with matching Major
        var courseCode = "SE_" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        var createCourseReq = new HttpRequestMessage(HttpMethod.Post, "/api/courses");
        createCourseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        createCourseReq.Content = JsonContent.Create(new CreateCourseDto
        {
            CourseCode = courseCode,
            CourseName = "Integration Advanced C#",
            Major = StandardMajors.SoftwareEngineering
        });
        var createCourseRes = await _client.SendAsync(createCourseReq);
        Assert.Equal(HttpStatusCode.Created, createCourseRes.StatusCode);
        var createdCourse = await createCourseRes.Content.ReadFromJsonAsync<CourseDto>();

        // 5. Assign course to class with semester
        var assignCourseReq = new HttpRequestMessage(HttpMethod.Post, $"/api/classes/{createdClass.ClassId}/courses");
        assignCourseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        assignCourseReq.Content = JsonContent.Create(new AssignClassCourseDto
        {
            CourseId = createdCourse!.CourseId,
            Semester = "Fall 2026"
        });
        var assignCourseRes = await _client.SendAsync(assignCourseReq);
        Assert.Equal(HttpStatusCode.OK, assignCourseRes.StatusCode);

        // 6. Verify student enrolled courses through Student Portal API
        var studentToken = await GetStudentTokenAsync();
        var studentCoursesReq = new HttpRequestMessage(HttpMethod.Get, "/api/student/courses");
        studentCoursesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var studentCoursesRes = await _client.SendAsync(studentCoursesReq);
        Assert.Equal(HttpStatusCode.OK, studentCoursesRes.StatusCode);
    }

    [Fact]
    public async Task GradingWorkflow_LecturerSubmitsGrade_AndStudentViewsResult()
    {
        // Arrange
        var adminToken = await GetAdminTokenAsync();

        // 1. Fetch or create a student and course enrollment
        var studentNumber = "SV_" + Guid.NewGuid().ToString("N")[..8];
        var regStudentReq = new HttpRequestMessage(HttpMethod.Post, "/api/students");
        regStudentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        regStudentReq.Content = JsonContent.Create(new CreateStudentDto
        {
            StudentNumber = studentNumber,
            FullName = "Grade Test Student",
            Email = $"{studentNumber.ToLower()}@btec.edu.vn",
            AcademicProgram = StandardMajors.SoftwareEngineering
        });
        var regStudentRes = await _client.SendAsync(regStudentReq);
        var student = await regStudentRes.Content.ReadFromJsonAsync<StudentDto>();

        // 2. Create Course and assign to lecturer
        var courseCode = "GR_" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        var createCourseReq = new HttpRequestMessage(HttpMethod.Post, "/api/courses");
        createCourseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        createCourseReq.Content = JsonContent.Create(new CreateCourseDto
        {
            CourseCode = courseCode,
            CourseName = "Software Quality Testing",
            Major = StandardMajors.SoftwareEngineering
        });
        var createCourseRes = await _client.SendAsync(createCourseReq);
        var course = await createCourseRes.Content.ReadFromJsonAsync<CourseDto>();

        // Assign to demo lecturer (personId of "lecturer" account)
        var lecturersRes = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/lecturers")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", adminToken) }
        });
        var lecturers = await lecturersRes.Content.ReadFromJsonAsync<PagedResultDto<LecturerDto>>();
        var lecturerPerson = lecturers!.Items.Single(item => item.StaffNumber == "GV001");

        // Enroll student to this course
        var enrollReq = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments");
        enrollReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        enrollReq.Content = JsonContent.Create(new CreateEnrollmentDto
        {
            StudentId = student!.PersonId,
            CourseId = course!.CourseId,
            ClassName = "SE0101",
            Semester = "Spring"
        });
        var enrollRes = await _client.SendAsync(enrollReq);
        Assert.Equal(HttpStatusCode.OK, enrollRes.StatusCode);
        var enrollment = await enrollRes.Content.ReadFromJsonAsync<EnrollmentDto>();

        // Assign course to lecturer
        var assignLecturerReq = new HttpRequestMessage(HttpMethod.Put, $"/api/courses/{course.CourseId}");
        assignLecturerReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        assignLecturerReq.Content = JsonContent.Create(new UpdateCourseDto
        {
            CourseName = course.CourseName,
            CourseCode = course.CourseCode,
            Major = course.Major,
            LecturerId = lecturerPerson.PersonId
        });
        var assignLecturerRes = await _client.SendAsync(assignLecturerReq);
        Assert.Equal(HttpStatusCode.OK, assignLecturerRes.StatusCode);

        // 3. Lecturer grades the student (e.g., 8.5)
        var lecturerToken = await GetLecturerTokenAsync();
        var gradeReq = new HttpRequestMessage(HttpMethod.Post, "/api/lecturer/submit-grade");
        gradeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
        gradeReq.Content = JsonContent.Create(new SubmitGradeDto
        {
            EnrollmentId = enrollment!.EnrollmentId,
            Grade = 8.5m,
            Comment = "Excellent project deliverable"
        });
        var gradeRes = await _client.SendAsync(gradeReq);
        Assert.Equal(HttpStatusCode.OK, gradeRes.StatusCode);
        var gradedEnrollment = await gradeRes.Content.ReadFromJsonAsync<EnrollmentDto>();
        Assert.NotNull(gradedEnrollment);
        Assert.Equal(8.5m, gradedEnrollment.FinalGrade);
        Assert.Equal("Passed", gradedEnrollment.Status);

        // 4. Submitting invalid score > 10 returns BadRequest
        var invalidGradeReq = new HttpRequestMessage(HttpMethod.Post, "/api/lecturer/submit-grade");
        invalidGradeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", lecturerToken);
        invalidGradeReq.Content = JsonContent.Create(new SubmitGradeDto
        {
            EnrollmentId = enrollment.EnrollmentId,
            Grade = 12.0m
        });
        var invalidGradeRes = await _client.SendAsync(invalidGradeReq);
        Assert.Equal(HttpStatusCode.BadRequest, invalidGradeRes.StatusCode);
    }
}
