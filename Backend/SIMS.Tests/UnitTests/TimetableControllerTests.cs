using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.API.Controllers;
using SIMS.Application.DTOs;
using SIMS.Core.Entities;
using SIMS.Infrastructure.Data;

namespace SIMS.Tests.UnitTests;

public class TimetableControllerTests
{
    [Fact]
    public async Task RoomCannotBeDeletedWhenItHasScheduledSessions()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var controller = new RoomsController(db);

        var result = await controller.Delete(1);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.True(await db.Rooms.AnyAsync(room => room.Id == 1));
    }

    [Fact]
    public async Task SchedulingRejectsDateOutsideAssignedTerm()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.CreateOne(new CreateScheduleSessionDto
        {
            ClassId = 1,
            ClassCourseId = 1,
            RoomId = 1,
            SessionDate = DateTime.Today.AddDays(-20),
            Slot = 1
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(await db.ScheduleSessions.ToListAsync());
    }

    [Fact]
    public async Task SchedulingRejectsCompletedTerm()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var term = await db.Semesters.FindAsync(1);
        term!.TermStatus = "Completed";
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.CreateOne(new CreateScheduleSessionDto
        {
            ClassId = 1,
            ClassCourseId = 1,
            RoomId = 1,
            SessionDate = DateTime.Today,
            Slot = 1
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Single(await db.ScheduleSessions.ToListAsync());
    }

    [Fact]
    public async Task AttendanceCanBeSavedWithAbsenceNoteForAssignedLecturer()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Lecturer", 8);

        var result = await controller.SaveAttendance(1, new SaveAttendanceDto
        {
            Records = [new AttendanceEntryDto { StudentId = 12, Attended = false, AbsenceReason = "Medical appointment" }]
        });

        Assert.IsType<NoContentResult>(result);
        var attendance = await db.AttendanceRecords.SingleAsync();
        Assert.False(attendance.Attended);
        Assert.Equal("Medical appointment", attendance.AbsenceReason);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task AttendanceCannotBeSavedForPastOrFutureSessions(int dayOffset)
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        (await db.ScheduleSessions.FindAsync(1))!.SessionDate = DateTime.Today.AddDays(dayOffset);
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Lecturer", 8);

        var result = await controller.SaveAttendance(1, new SaveAttendanceDto
        {
            Records = [new AttendanceEntryDto { StudentId = 12, Attended = false }]
        });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var message = badRequest.Value!.GetType().GetProperty("message")!.GetValue(badRequest.Value);
        Assert.Contains("only be recorded on the scheduled class date", message!.ToString());
        Assert.Empty(await db.AttendanceRecords.ToListAsync());
    }

    [Theory]
    [InlineData(1, 20, "Eligible")]
    [InlineData(2, 40, "Failed Attendance")]
    public async Task AttendanceSummaryCalculatesAbsenceThreshold(int absentSessions, decimal expectedRate, string expectedStatus)
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        for (var index = 1; index < 5; index++)
        {
            db.ScheduleSessions.Add(new ScheduleSession
            {
                Id = index + 1,
                ClassId = 1,
                ClassCourseId = 1,
                SemesterId = 1,
                RoomId = 1,
                SessionDate = DateTime.Today.AddDays(-index),
                Slot = 1
            });
        }
        await db.SaveChangesAsync();
        for (var index = 0; index < absentSessions; index++)
        {
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                ScheduleSessionId = index + 1,
                StudentId = 12,
                Attended = false
            });
        }
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Lecturer", 8);

        var result = await controller.GetAttendanceSummary(1, 1);
        var summaries = Assert.IsAssignableFrom<IEnumerable<AttendanceSummaryDto>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var summary = Assert.Single(summaries);

        Assert.Equal(5, summary.TotalSessions);
        Assert.Equal(absentSessions, summary.AbsentCount);
        Assert.Equal(expectedRate, summary.AbsenceRate);
        Assert.Equal(expectedStatus, summary.Status);
    }

    [Fact]
    public async Task AttendanceSummaryCanBeFilteredToOneClassCourse()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var cls = await db.Classes.FindAsync(1);
        var term = await db.Semesters.FindAsync(1);
        var course = await db.Courses.FindAsync(3);
        var lecturer = await db.Lecturers.FindAsync(8);
        db.ClassCourses.Add(new ClassCourse
        {
            ClassCourseId = 3,
            ClassId = 1,
            Class = cls!,
            CourseId = 3,
            Course = course!,
            LecturerId = 8,
            Lecturer = lecturer,
            Semester = "Spring"
        });
        db.ScheduleSessions.Add(new ScheduleSession
        {
            Id = 2,
            ClassId = 1,
            Class = cls!,
            ClassCourseId = 3,
            SemesterId = 1,
            Semester = term!,
            RoomId = 1,
            SessionDate = DateTime.Today.AddDays(-1),
            Slot = 1
        });
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        db.AttendanceRecords.Add(new AttendanceRecord
        {
            ScheduleSessionId = 2,
            StudentId = 12,
            Attended = false
        });
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.GetAttendanceSummary(1, 1, 3);
        var summaries = Assert.IsAssignableFrom<IEnumerable<AttendanceSummaryDto>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var summary = Assert.Single(summaries);

        Assert.Equal(1, summary.TotalSessions);
        Assert.Equal(1, summary.AbsentCount);
        Assert.Equal("CS102", summary.CourseCodes);
    }

    [Fact]
    public async Task StudentAttendanceSummaryOnlyIncludesTheirEnrolledClass()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        db.AttendanceRecords.Add(new AttendanceRecord
        {
            ScheduleSessionId = 1,
            StudentId = 12,
            Attended = false
        });
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Student", 12);

        var result = await controller.GetMyAttendanceSummary();
        var summaries = Assert.IsAssignableFrom<IEnumerable<AttendanceSummaryDto>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var summary = Assert.Single(summaries);

        Assert.Equal(1, summary.TotalSessions);
        Assert.Equal(1, summary.AbsentCount);
        Assert.Equal(100m, summary.AbsenceRate);
        Assert.Equal("Failed Attendance", summary.Status);
    }

    [Fact]
    public async Task SchedulingRejectsRoomConflictWithExistingClassDetails()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.CreateOne(new CreateScheduleSessionDto
        {
            ClassId = 2,
            ClassCourseId = 2,
            RoomId = 1,
            SessionDate = DateTime.Today,
            Slot = 2
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(await db.ScheduleSessions.ToListAsync());
    }

    [Fact]
    public async Task SchedulingRejectsLecturerConflictAcrossClasses()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.CreateOne(new CreateScheduleSessionDto
        {
            ClassId = 2,
            ClassCourseId = 2,
            RoomId = 2,
            SessionDate = DateTime.Today,
            Slot = 2
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(await db.ScheduleSessions.ToListAsync());
    }

    [Fact]
    public async Task SchedulingRejectsClassConflictInDifferentRoom()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        var controller = CreateSchedulesController(db, "Admin", 100);

        var result = await controller.CreateOne(new CreateScheduleSessionDto
        {
            ClassId = 1,
            ClassCourseId = 1,
            RoomId = 2,
            SessionDate = DateTime.Today,
            Slot = 2
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(await db.ScheduleSessions.ToListAsync());
    }

    [Fact]
    public async Task StudentTimetableOnlyReturnsSessionsForEnrolledClasses()
    {
        await using var db = CreateDatabase();
        await SeedSessionAsync(db);
        db.ScheduleSessions.Add(new ScheduleSession
        {
            Id = 2,
            ClassId = 2,
            ClassCourseId = 2,
            SemesterId = 1,
            RoomId = 2,
            SessionDate = DateTime.Today,
            Slot = 3
        });
        db.Students.Add(new Student
        {
            PersonId = 12,
            StudentNumber = "ST0001",
            FullName = "Test Student",
            Email = "student@example.test"
        });
        db.ClassStudents.Add(new ClassStudent { ClassId = 1, StudentId = 12 });
        await db.SaveChangesAsync();
        var controller = CreateSchedulesController(db, "Student", 12);

        var result = await controller.GetWeek(DateTime.Today);
        var sessions = Assert.IsAssignableFrom<IEnumerable<ScheduleSessionDto>>(Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Single(sessions);
        Assert.Equal(1, Assert.Single(sessions).ClassId);
    }

    [Fact]
    public async Task RoomCreateRequiresBuildingRoomNameConvention()
    {
        await using var db = CreateDatabase();
        var controller = new RoomsController(db);

        var result = await controller.Create(new SaveRoomDto
        {
            RoomName = "Room 1",
            Building = "London",
            Capacity = 20
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.Rooms.ToListAsync());
    }

    [Fact]
    public async Task RoomCanBeCreatedUpdatedAndDeletedWhenUnassigned()
    {
        await using var db = CreateDatabase();
        var controller = new RoomsController(db);
        var created = await controller.Create(new SaveRoomDto
        {
            RoomName = "Manchester 20",
            Building = "Manchester",
            Capacity = 45,
            IsActive = true
        });
        var id = Assert.IsType<CreatedAtActionResult>(created.Result).Value is RoomDto room ? room.Id : 0;

        var updated = await controller.Update(id, new SaveRoomDto
        {
            RoomName = "Manchester 20",
            Building = "Manchester",
            Capacity = 50,
            IsActive = false
        });
        var deleted = await controller.Delete(id);

        Assert.IsType<OkObjectResult>(updated.Result);
        Assert.IsType<NoContentResult>(deleted);
        Assert.Empty(await db.Rooms.ToListAsync());
    }

    private static SIMSDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<SIMSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SIMSDbContext(options);
    }

    private static async Task SeedSessionAsync(SIMSDbContext db)
    {
        var term = new Semester
        {
            SemesterId = 1,
            SemesterName = "Spring",
            AcademicYear = DateTime.Today.Year.ToString(),
            StartDate = DateTime.Today.AddDays(-5),
            EndDate = DateTime.Today.AddDays(40),
            TermStatus = "In Progress"
        };
        var cls = new ClassEntity
        {
            ClassId = 1,
            ClassCode = "SE0101",
            ClassName = "Class SE0101",
            Major = "Software Engineering",
            CohortCode = "01",
            SemesterId = 1,
            Semester = term
        };
        var lecturer = new Lecturer
        {
            PersonId = 8,
            StaffNumber = "LEC0008",
            FullName = "Test Lecturer",
            Email = "lecturer@example.test"
        };
        var course = new Course { CourseId = 2, CourseName = "Programming", CourseCode = "CS101" };
        var classCourse = new ClassCourse
        {
            ClassCourseId = 1,
            ClassId = 1,
            Class = cls,
            CourseId = 2,
            Course = course,
            LecturerId = 8,
            Lecturer = lecturer,
            Semester = "Spring"
        };
        var room = new Room { Id = 1, RoomName = "London 01", Building = "London", Capacity = 30, IsActive = true };
        var session = new ScheduleSession
        {
            Id = 1,
            ClassId = 1,
            Class = cls,
            ClassCourseId = 1,
            ClassCourse = classCourse,
            SemesterId = 1,
            Semester = term,
            RoomId = 1,
            Room = room,
            SessionDate = DateTime.Today,
            Slot = 2
        };
        var secondClass = new ClassEntity
        {
            ClassId = 2,
            ClassCode = "SE0102",
            ClassName = "Class SE0102",
            Major = "Software Engineering",
            CohortCode = "01",
            SemesterId = 1,
            Semester = term
        };
        var secondCourse = new Course { CourseId = 3, CourseName = "Programming 2", CourseCode = "CS102" };
        var secondClassCourse = new ClassCourse
        {
            ClassCourseId = 2,
            ClassId = 2,
            Class = secondClass,
            CourseId = 3,
            Course = secondCourse,
            LecturerId = 8,
            Lecturer = lecturer,
            Semester = "Spring"
        };
        var secondRoom = new Room { Id = 2, RoomName = "London 02", Building = "London", Capacity = 30, IsActive = true };
        db.AddRange(term, cls, lecturer, course, classCourse, room, session, secondClass, secondCourse, secondClassCourse, secondRoom);
        await db.SaveChangesAsync();
    }

    private static SchedulesController CreateSchedulesController(SIMSDbContext db, string role, int personId)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, role),
            new Claim("PersonId", personId.ToString())
        ], "Test");
        return new SchedulesController(db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }
}
