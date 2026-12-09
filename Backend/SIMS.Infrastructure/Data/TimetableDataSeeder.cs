using Microsoft.EntityFrameworkCore;
using SIMS.Core.Entities;

namespace SIMS.Infrastructure.Data;

public static class TimetableDataSeeder
{
    public static async Task SeedSampleSchedulesAsync(
        SIMSDbContext db,
        CancellationToken cancellationToken = default)
    {
        var terms = await db.Semesters
            .Where(term => term.AcademicYear == "2026"
                && (term.SemesterName == "Spring" || term.SemesterName == "Summer" || term.SemesterName == "Fall"))
            .ToListAsync(cancellationToken);
        var rooms = await db.Rooms.Where(room => room.IsActive).OrderBy(room => room.Id).ToListAsync(cancellationToken);
        if (rooms.Count == 0) return;

        foreach (var term in terms)
        {
            if (await db.ScheduleSessions.AnyAsync(session => session.SemesterId == term.SemesterId, cancellationToken))
                continue;

            var classCourses = await db.ClassCourses
                .Include(classCourse => classCourse.Class).ThenInclude(cls => cls.ClassStudents)
                .Include(classCourse => classCourse.Lecturer)
                .Where(classCourse => classCourse.Class.SemesterId == term.SemesterId
                    && classCourse.LecturerId != null
                    && (classCourse.Semester == term.SemesterName
                        || classCourse.Semester == $"{term.SemesterName} {term.AcademicYear}"))
                .OrderBy(classCourse => classCourse.Class.ClassCode)
                .ThenBy(classCourse => classCourse.ClassCourseId)
                .ToListAsync(cancellationToken);
            if (classCourses.Count == 0) continue;

            var sample = classCourses[0];
            var pastDates = FindPastDates(term.StartDate.Date, term.EndDate.Date, DayOfWeek.Tuesday, 5);
            var futureDate = FindDate(term.StartDate.Date, term.EndDate.Date, DayOfWeek.Saturday, beforeToday: false);
            var dates = pastDates.Concat(futureDate.HasValue
                ? new[] { futureDate.Value }
                : Array.Empty<DateTime>());
            foreach (var date in dates)
            {
                var slot = date < DateTime.Today ? 1 : 2;
                var room = rooms.FirstOrDefault(candidate =>
                    !db.ScheduleSessions.Any(session => session.RoomId == candidate.Id
                        && session.SessionDate == date && session.Slot == slot)
                    && !db.ScheduleSessions.Any(session => session.ClassId == sample.ClassId
                        && session.SessionDate == date && session.Slot == slot)
                    && !db.ScheduleSessions.Any(session => session.ClassCourse.LecturerId == sample.LecturerId
                        && session.SessionDate == date && session.Slot == slot));
                if (room == null) continue;

                var session = new ScheduleSession
                {
                    ClassId = sample.ClassId,
                    ClassCourseId = sample.ClassCourseId,
                    SemesterId = term.SemesterId,
                    RoomId = room.Id,
                    SessionDate = date,
                    Slot = slot
                };
                db.ScheduleSessions.Add(session);
                await db.SaveChangesAsync(cancellationToken);

                if (date >= DateTime.Today) continue;
                var students = sample.Class.ClassStudents.ToList();
                for (var index = 0; index < students.Count; index++)
                {
                    var seededAbsence = pastDates.Count >= 5
                        && students.Count > 1
                        && index == students.Count - 1
                        && pastDates.Take(2).Contains(date);
                    var attended = !seededAbsence;
                    db.AttendanceRecords.Add(new AttendanceRecord
                    {
                        ScheduleSessionId = session.Id,
                        StudentId = students[index].StudentId,
                        Attended = attended,
                        AbsenceReason = attended ? null : "Seeded absence note."
                    });
                }
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static DateTime? FindDate(DateTime start, DateTime end, DayOfWeek dayOfWeek, bool beforeToday)
    {
        var matches = new List<DateTime>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            if (date.DayOfWeek == dayOfWeek
                && (beforeToday ? date < DateTime.Today : date >= DateTime.Today))
                matches.Add(date);
        }

        return matches.Count == 0 ? null : beforeToday ? matches[^1] : matches[0];
    }

    private static List<DateTime> FindPastDates(DateTime start, DateTime end, DayOfWeek dayOfWeek, int count)
    {
        var matches = new List<DateTime>();
        for (var date = start; date <= end && date < DateTime.Today; date = date.AddDays(1))
        {
            if (date.DayOfWeek == dayOfWeek)
                matches.Add(date);
        }

        return matches.TakeLast(count).ToList();
    }
}
