using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Core.Entities;
using SIMS.Infrastructure.Data;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/schedules")]
[Authorize(Roles = "Admin,Lecturer,Student")]
public class SchedulesController(SIMSDbContext db, TimeProvider? timeProvider = null) : ControllerBase
{
    private const int MinimumSlot = 1;
    private const int MaximumSlot = 7;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    [HttpGet("years")]
    public async Task<ActionResult<IEnumerable<string>>> GetYears() =>
        Ok(await db.Semesters.AsNoTracking().Select(term => term.AcademicYear).Distinct().OrderBy(year => year).ToListAsync());

    [HttpGet("weeks")]
    public async Task<ActionResult<IEnumerable<object>>> GetWeeks([FromQuery] string year)
    {
        var terms = await db.Semesters.AsNoTracking().Where(term => term.AcademicYear == year).ToListAsync();
        var weeks = terms.SelectMany(term => EnumerateWeeks(term.StartDate.Date, term.EndDate.Date))
            .Distinct().OrderBy(start => start)
            .Select(start => new
            {
                StartDate = start,
                EndDate = start.AddDays(6),
                Label = $"{start:dd/MM} To {start.AddDays(6):dd/MM}"
            });
        return Ok(weeks);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ScheduleSessionDto>>> GetWeek([FromQuery] DateTime weekStart)
    {
        var start = weekStart.Date;
        var end = start.AddDays(7);
        var sessions = await db.ScheduleSessions.AsNoTracking()
            .Where(session => session.SessionDate >= start && session.SessionDate < end)
            .Include(session => session.Class)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Course)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Lecturer)
            .Include(session => session.Semester)
            .Include(session => session.Room)
            .Include(session => session.AttendanceRecords)
            .ToListAsync();
        int? personId = User.IsInRole("Admin") ? null : CurrentPersonId();
        if (User.IsInRole("Lecturer"))
            sessions = sessions.Where(session => session.ClassCourse.LecturerId == personId!.Value).ToList();
        else if (User.IsInRole("Student"))
        {
            var classIds = await db.ClassStudents.Where(link => link.StudentId == personId!.Value)
                .Select(link => link.ClassId).ToListAsync();
            sessions = sessions.Where(session => classIds.Contains(session.ClassId)).ToList();
        }

        return Ok(sessions.Select(session => ToDto(session, User.IsInRole("Student") ? personId : null)));
    }

    [HttpGet("term")]
    public async Task<ActionResult<IEnumerable<ScheduleSessionDto>>> GetTermSessions(
        [FromQuery] int semesterId,
        [FromQuery] int? classId)
    {
        var sessions = await db.ScheduleSessions.AsNoTracking()
            .Where(session => session.SemesterId == semesterId && (!classId.HasValue || session.ClassId == classId.Value))
            .Include(session => session.Class)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Course)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Lecturer)
            .Include(session => session.Semester)
            .Include(session => session.Room)
            .Include(session => session.AttendanceRecords)
            .ToListAsync();
        int? personId = User.IsInRole("Admin") ? null : CurrentPersonId();
        if (User.IsInRole("Lecturer"))
            sessions = sessions.Where(session => session.ClassCourse.LecturerId == personId!.Value).ToList();
        else if (User.IsInRole("Student"))
        {
            var classIds = await db.ClassStudents.Where(link => link.StudentId == personId!.Value)
                .Select(link => link.ClassId).ToListAsync();
            sessions = sessions.Where(session => classIds.Contains(session.ClassId)).ToList();
        }

        return Ok(sessions.Select(session => ToDto(session, User.IsInRole("Student") ? personId : null)));
    }

    [HttpGet("today")]
    [Authorize(Roles = "Admin,Lecturer")]
    public async Task<ActionResult<IEnumerable<ScheduleSessionDto>>> GetTodaySessions(
        [FromQuery] int semesterId,
        [FromQuery] int classId,
        [FromQuery] int classCourseId)
    {
        var classCourseQuery = db.ClassCourses.AsNoTracking()
            .Where(classCourse => classCourse.ClassCourseId == classCourseId
                && classCourse.ClassId == classId
                && classCourse.Class.SemesterId == semesterId);
        if (!await classCourseQuery.AnyAsync())
            return NotFound(new { message = "The selected class course or Academic Term was not found." });
        if (User.IsInRole("Lecturer")
            && !await classCourseQuery.AnyAsync(classCourse => classCourse.LecturerId == CurrentPersonId()))
            return Forbid();

        var today = Today;
        var sessions = await db.ScheduleSessions.AsNoTracking()
            .Where(session => session.SemesterId == semesterId
                && session.ClassId == classId
                && session.ClassCourseId == classCourseId
                && session.SessionDate == today)
            .Include(session => session.Class)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Course)
            .Include(session => session.ClassCourse).ThenInclude(cc => cc.Lecturer)
            .Include(session => session.Semester)
            .Include(session => session.Room)
            .Include(session => session.AttendanceRecords)
            .ToListAsync();

        return Ok(sessions.Select(session => ToDto(session, null)));
    }

    [HttpGet("{sessionId:int}")]
    [Authorize(Roles = "Admin,Lecturer")]
    public async Task<ActionResult<ScheduleSessionDto>> GetSession(int sessionId)
    {
        var session = await LoadSession(sessionId);
        if (session == null) return NotFound(new { message = "Session was not found." });
        if (!CanAccessSession(session)) return Forbid();
        return Ok(ToDto(session, null));
    }

    [HttpGet("attendance-summary")]
    [Authorize(Roles = "Admin,Lecturer")]
    public async Task<ActionResult<IEnumerable<AttendanceSummaryDto>>> GetAttendanceSummary(
        [FromQuery] int semesterId,
        [FromQuery] int classId,
        [FromQuery] int? classCourseId = null)
    {
        var classEntity = await db.Classes.AsNoTracking()
            .FirstOrDefaultAsync(item => item.ClassId == classId && item.SemesterId == semesterId);
        if (classEntity == null) return NotFound(new { message = "Class or Academic Term was not found." });
        if (classCourseId.HasValue && !await db.ClassCourses.AnyAsync(item =>
                item.ClassCourseId == classCourseId.Value
                && item.ClassId == classId
                && item.Class.SemesterId == semesterId))
            return BadRequest(new { message = "The selected course is not assigned to this class and Academic Term." });
        if (User.IsInRole("Lecturer") && !await CanAccessClass(semesterId, classId))
            return Forbid();

        return Ok(await BuildAttendanceSummary(semesterId, classId, classCourseId: classCourseId));
    }

    [HttpGet("my-attendance-summary")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<IEnumerable<AttendanceSummaryDto>>> GetMyAttendanceSummary()
    {
        var studentId = CurrentPersonId();
        var classIds = await db.ClassStudents
            .Where(link => link.StudentId == studentId)
            .Select(link => link.ClassId)
            .Distinct()
            .ToListAsync();
        var summaries = new List<AttendanceSummaryDto>();

        foreach (var classId in classIds)
        {
            var semesterId = await db.Classes
                .Where(cls => cls.ClassId == classId)
                .Select(cls => cls.SemesterId)
                .FirstOrDefaultAsync();
            if (!semesterId.HasValue) continue;

            var classSummary = await BuildAttendanceSummary(semesterId.Value, classId, studentId);
            summaries.AddRange(classSummary);
        }

        return Ok(summaries);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BatchScheduleResultDto>> CreateOne(CreateScheduleSessionDto dto)
    {
        var setup = await ValidateSetup(dto.ClassId, dto.ClassCourseId, dto.RoomId);
        if (setup.Error != null) return BadRequest(new { message = setup.Error });
        var reason = await ValidateSlot(dto.ClassId, setup.Term!, setup.Room!, setup.LecturerId,
            dto.SessionDate.Date, dto.Slot);
        if (reason != null) return Conflict(new { message = reason });
        var session = NewSession(dto.ClassId, dto.ClassCourseId, setup.Term!, setup.Room!, dto.SessionDate.Date, dto.Slot);
        db.ScheduleSessions.Add(session);
        await db.SaveChangesAsync();
        return Ok(new BatchScheduleResultDto { CreatedCount = 1 });
    }

    [HttpPost("recurring")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BatchScheduleResultDto>> CreateRecurring(CreateScheduleBatchDto dto)
    {
        if (dto.Slots.Length == 0 || dto.Slots.Any(slot => slot < MinimumSlot || slot > MaximumSlot))
            return BadRequest(new { message = "Select one or more valid slots (1-7)." });
        if (dto.Weekdays.Length == 0 || dto.Weekdays.Any(day => day < 1 || day > 7))
            return BadRequest(new { message = "Select one or more weekdays (1=Monday through 7=Sunday)." });
        var setup = await ValidateSetup(dto.ClassId, dto.ClassCourseId, dto.RoomId);
        if (setup.Error != null) return BadRequest(new { message = setup.Error });
        var term = setup.Term!;
        var result = new BatchScheduleResultDto();
        var proposed = EnumerateDates(term.StartDate.Date, term.EndDate.Date)
            .Where(date => dto.Weekdays.Contains(((int)date.DayOfWeek + 6) % 7 + 1))
            .SelectMany(date => dto.Slots.Distinct().OrderBy(slot => slot).Select(slot => (date, slot)));

        foreach (var (date, slot) in proposed)
        {
            var reason = await ValidateSlot(dto.ClassId, term, setup.Room!, setup.LecturerId, date, slot);
            if (reason != null)
            {
                result.Skipped.Add($"{date:dd/MM/yyyy} Slot {slot}: {reason}");
                continue;
            }
            db.ScheduleSessions.Add(NewSession(dto.ClassId, dto.ClassCourseId, term, setup.Room!, date, slot));
            result.CreatedCount++;
        }

        await db.SaveChangesAsync();
        return Ok(result);
    }

    [HttpGet("{sessionId:int}/attendance")]
    [Authorize(Roles = "Admin,Lecturer")]
    public async Task<ActionResult<IEnumerable<AttendanceDto>>> GetAttendance(int sessionId)
    {
        var session = await LoadSession(sessionId);
        if (session == null) return NotFound(new { message = "Session was not found." });
        if (!CanAccessSession(session)) return Forbid();
        var records = await db.ClassStudents.Where(link => link.ClassId == session.ClassId)
            .Include(link => link.Student).ToListAsync();
        return Ok(records.Select(link =>
        {
            var attendance = session.AttendanceRecords.FirstOrDefault(record => record.StudentId == link.StudentId);
            return new AttendanceDto
            {
                StudentId = link.StudentId,
                StudentNumber = link.Student.StudentNumber,
                FullName = link.Student.FullName,
                Email = link.Student.Email,
                Attended = attendance?.Attended,
                AbsenceReason = attendance?.AbsenceReason
            };
        }));
    }

    [HttpPut("{sessionId:int}/attendance")]
    [Authorize(Roles = "Admin,Lecturer")]
    public async Task<IActionResult> SaveAttendance(int sessionId, SaveAttendanceDto dto)
    {
        var session = await LoadSession(sessionId);
        if (session == null) return NotFound(new { message = "Session was not found." });
        if (!CanAccessSession(session)) return Forbid();
        if (session.SessionDate.Date != Today)
            return BadRequest(new { message = "Attendance can only be recorded on the scheduled class date. Past and future sessions are read-only." });
        var studentIds = await db.ClassStudents.Where(link => link.ClassId == session.ClassId)
            .Select(link => link.StudentId).ToListAsync();
        if (dto.Records.Any(record => !studentIds.Contains(record.StudentId)))
            return BadRequest(new { message = "Attendance contains a student who is not enrolled in this class." });
        foreach (var item in dto.Records)
        {
            var record = session.AttendanceRecords.FirstOrDefault(existing => existing.StudentId == item.StudentId);
            if (record == null)
            {
                record = new AttendanceRecord { ScheduleSessionId = sessionId, StudentId = item.StudentId };
                db.AttendanceRecords.Add(record);
            }
            record.Attended = item.Attended;
            record.AbsenceReason = item.Attended == false ? item.AbsenceReason?.Trim() : null;
        }
        await db.SaveChangesAsync();
        return NoContent();
    }

    private DateTime Today => _timeProvider.GetLocalNow().Date;

    private async Task<bool> CanAccessClass(int semesterId, int classId) =>
        await db.ClassCourses.AnyAsync(classCourse =>
            classCourse.ClassId == classId
            && classCourse.Class.SemesterId == semesterId
            && classCourse.LecturerId == CurrentPersonId());

    private async Task<List<AttendanceSummaryDto>> BuildAttendanceSummary(
        int semesterId,
        int classId,
        int? studentId = null,
        int? classCourseId = null)
    {
        var classEntity = await db.Classes.AsNoTracking()
            .Include(cls => cls.Semester)
            .Include(cls => cls.ClassStudents).ThenInclude(link => link.Student)
            .Include(cls => cls.ClassCourses).ThenInclude(classCourse => classCourse.Course)
            .FirstAsync(cls => cls.ClassId == classId && cls.SemesterId == semesterId);
        var students = classEntity.ClassStudents
            .Where(link => !studentId.HasValue || link.StudentId == studentId.Value)
            .Select(link => link.Student)
            .ToList();
        var sessionIds = await db.ScheduleSessions.AsNoTracking()
            .Where(session => session.ClassId == classId
                && session.SemesterId == semesterId
                && (!classCourseId.HasValue || session.ClassCourseId == classCourseId.Value))
            .Select(session => session.Id)
            .ToListAsync();
        var totalSessions = sessionIds.Count;
        var absentCounts = sessionIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.AttendanceRecords.AsNoTracking()
                .Where(record => sessionIds.Contains(record.ScheduleSessionId) && record.Attended == false)
                .GroupBy(record => record.StudentId)
                .Select(group => new { StudentId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.StudentId, item => item.Count);
        var termName = $"{classEntity.Semester!.SemesterName} {classEntity.Semester.AcademicYear}";
        var courseCodes = string.Join(", ", classEntity.ClassCourses
            .Where(classCourse => (!classCourseId.HasValue || classCourse.ClassCourseId == classCourseId.Value)
                && (string.Equals(classCourse.Semester, classEntity.Semester.SemesterName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(classCourse.Semester, termName, StringComparison.OrdinalIgnoreCase)))
            .Select(classCourse => classCourse.Course.CourseCode)
            .Distinct()
            .OrderBy(courseCode => courseCode));

        return students.Select(student =>
        {
            var absentCount = absentCounts.GetValueOrDefault(student.PersonId);
            var absenceRate = totalSessions == 0 ? 0m : Math.Round(absentCount * 100m / totalSessions, 1);
            return new AttendanceSummaryDto
            {
                StudentId = student.PersonId,
                StudentNumber = student.StudentNumber,
                FullName = student.FullName,
                Email = student.Email,
                ClassId = classEntity.ClassId,
                ClassCode = classEntity.ClassCode,
                CourseCodes = courseCodes,
                SemesterId = semesterId,
                TotalSessions = totalSessions,
                AbsentCount = absentCount,
                AbsenceRate = absenceRate,
                Status = absenceRate <= 20m ? "Eligible" : "Failed Attendance"
            };
        }).ToList();
    }

    private async Task<(Semester? Term, Room? Room, int? LecturerId, string? Error)> ValidateSetup(
        int classId, int classCourseId, int roomId)
    {
        var cls = await db.Classes.Include(item => item.Semester).FirstOrDefaultAsync(item => item.ClassId == classId);
        if (cls == null) return (null, null, null, "Class was not found.");
        if (cls.Semester == null) return (null, null, null, $"Class {cls.ClassCode} has no assigned Academic Term.");
        var classCourse = await db.ClassCourses.Include(item => item.Lecturer)
            .FirstOrDefaultAsync(item => item.ClassCourseId == classCourseId && item.ClassId == classId);
        if (classCourse == null) return (null, null, null, "The selected course is not assigned to this class.");
        if (!classCourse.LecturerId.HasValue || classCourse.Lecturer == null)
            return (null, null, null, $"Class {cls.ClassCode} has no assigned Lecturer for the selected course.");
        var termName = $"{cls.Semester.SemesterName} {cls.Semester.AcademicYear}";
        if (!string.Equals(classCourse.Semester, cls.Semester.SemesterName, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(classCourse.Semester, termName, StringComparison.OrdinalIgnoreCase))
            return (null, null, null, $"The selected course is assigned to {classCourse.Semester}, not {cls.Semester.SemesterName}.");
        var room = await db.Rooms.FirstOrDefaultAsync(item => item.Id == roomId);
        if (room == null) return (null, null, null, "Room was not found.");
        if (!room.IsActive) return (null, null, null, $"Room {room.RoomName} is inactive.");
        var term = cls.Semester;
        if (string.Equals(term.TermStatus, "Completed", StringComparison.OrdinalIgnoreCase) || term.EndDate.Date < DateTime.Today)
            return (null, null, null, $"Academic Term {term.SemesterName} {term.AcademicYear} is Completed; new sessions cannot be scheduled.");
        return (term, room, classCourse.LecturerId, null);
    }

    private async Task<string?> ValidateSlot(int classId, Semester term, Room room, int? lecturerId, DateTime date, int slot)
    {
        if (slot < MinimumSlot || slot > MaximumSlot) return "Slot must be between 1 and 7.";
        if (date < term.StartDate.Date || date > term.EndDate.Date)
            return $"Date {date:dd/MM/yyyy} is outside Academic Term {term.SemesterName} {term.AcademicYear} ({term.StartDate:dd/MM/yyyy} - {term.EndDate:dd/MM/yyyy}).";
        var roomBooking = await db.ScheduleSessions.Include(session => session.Class)
            .FirstOrDefaultAsync(session => session.RoomId == room.Id && session.SessionDate == date && session.Slot == slot);
        if (roomBooking != null)
            return $"Room conflict: {room.RoomName} is already booked for class {roomBooking.Class.ClassCode} on {date:dd/MM/yyyy} (Slot {slot}).";
        var classBooking = await db.ScheduleSessions.AnyAsync(session =>
            session.ClassId == classId && session.SessionDate == date && session.Slot == slot);
        if (classBooking) return $"Class conflict: this class already has a session on {date:dd/MM/yyyy} (Slot {slot}).";
        var lecturerBooking = await db.ScheduleSessions.Include(session => session.Class)
            .FirstOrDefaultAsync(session => session.ClassCourse.LecturerId == lecturerId
                && session.SessionDate == date && session.Slot == slot);
        if (lecturerBooking != null)
            return $"Lecturer conflict: {await db.People.Where(person => person.PersonId == lecturerId).Select(person => person.FullName).FirstOrDefaultAsync()} is already scheduled to teach class {lecturerBooking.Class.ClassCode} on {date:dd/MM/yyyy} (Slot {slot}).";
        return null;
    }

    private async Task<ScheduleSession?> LoadSession(int id) => await db.ScheduleSessions
        .Include(session => session.Class)
        .Include(session => session.ClassCourse).ThenInclude(cc => cc.Course)
        .Include(session => session.ClassCourse).ThenInclude(cc => cc.Lecturer)
        .Include(session => session.Semester)
        .Include(session => session.Room)
        .Include(session => session.AttendanceRecords)
        .FirstOrDefaultAsync(session => session.Id == id);

    private bool CanAccessSession(ScheduleSession session)
    {
        if (User.IsInRole("Admin")) return true;
        var id = CurrentPersonId();
        return User.IsInRole("Lecturer")
            ? session.ClassCourse.LecturerId == id
            : db.ClassStudents.Any(link => link.ClassId == session.ClassId && link.StudentId == id);
    }

    private int CurrentPersonId() =>
        int.TryParse(User.FindFirstValue("PersonId"), out var personId)
            ? personId
            : throw new UnauthorizedAccessException("Unable to identify the current user.");

    private static ScheduleSession NewSession(int classId, int classCourseId, Semester term, Room room, DateTime date, int slot) => new()
    {
        ClassId = classId,
        ClassCourseId = classCourseId,
        SemesterId = term.SemesterId,
        RoomId = room.Id,
        SessionDate = date,
        Slot = slot
    };

    private ScheduleSessionDto ToDto(ScheduleSession session, int? studentId)
    {
        var attendance = studentId.HasValue
            ? session.AttendanceRecords.FirstOrDefault(record => record.StudentId == studentId.Value)
            : null;
        var status = GetTermStatus(session.Semester);
        return new ScheduleSessionDto
        {
            Id = session.Id,
            ClassId = session.ClassId,
            ClassCode = session.Class.ClassCode,
            ClassCourseId = session.ClassCourseId,
            CourseCode = session.ClassCourse.Course.CourseCode,
            CourseName = session.ClassCourse.Course.CourseName,
            SemesterId = session.SemesterId,
            TermName = $"{session.Semester.SemesterName} {session.Semester.AcademicYear}",
            TermStatus = status,
            TermStartDate = session.Semester.StartDate,
            TermEndDate = session.Semester.EndDate,
            RoomName = session.Room.RoomName,
            LecturerName = session.ClassCourse.Lecturer?.FullName ?? string.Empty,
            SessionDate = session.SessionDate,
            Slot = session.Slot,
            Attended = attendance?.Attended,
            AbsenceReason = attendance?.AbsenceReason,
            CanRecordAttendance = session.SessionDate.Date == Today
        };
    }

    private static IEnumerable<DateTime> EnumerateDates(DateTime start, DateTime end)
    {
        for (var date = start; date <= end; date = date.AddDays(1)) yield return date;
    }

    private static IEnumerable<DateTime> EnumerateWeeks(DateTime start, DateTime end)
    {
        var monday = start.AddDays(-(((int)start.DayOfWeek + 6) % 7));
        while (monday <= end)
        {
            yield return monday;
            monday = monday.AddDays(7);
        }
    }

    private string GetTermStatus(Semester term)
    {
        if (string.Equals(term.TermStatus, "Completed", StringComparison.OrdinalIgnoreCase) || term.EndDate.Date < Today)
            return "Completed";
        if (term.StartDate.Date > Today) return "Upcoming";
        return "In Progress";
    }
}
