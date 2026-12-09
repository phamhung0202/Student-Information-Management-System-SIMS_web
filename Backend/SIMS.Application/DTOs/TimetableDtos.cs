namespace SIMS.Application.DTOs;

public class RoomDto
{
    public int Id { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsActive { get; set; }
}

public class SaveRoomDto
{
    public string RoomName { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ScheduleSessionDto
{
    public int Id { get; set; }
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public int ClassCourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int SemesterId { get; set; }
    public string TermName { get; set; } = string.Empty;
    public string TermStatus { get; set; } = string.Empty;
    public DateTime TermStartDate { get; set; }
    public DateTime TermEndDate { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string LecturerName { get; set; } = string.Empty;
    public DateTime SessionDate { get; set; }
    public int Slot { get; set; }
    public bool? Attended { get; set; }
    public string? AbsenceReason { get; set; }
    public bool CanRecordAttendance { get; set; }
}

public class CreateScheduleBatchDto
{
    public int ClassId { get; set; }
    public int ClassCourseId { get; set; }
    public int RoomId { get; set; }
    public int[] Slots { get; set; } = Array.Empty<int>();
    public int[] Weekdays { get; set; } = Array.Empty<int>();
}

public class CreateScheduleSessionDto
{
    public int ClassId { get; set; }
    public int ClassCourseId { get; set; }
    public int RoomId { get; set; }
    public DateTime SessionDate { get; set; }
    public int Slot { get; set; }
}

public class AttendanceDto
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool? Attended { get; set; }
    public string? AbsenceReason { get; set; }
}

public class AttendanceSummaryDto
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string CourseCodes { get; set; } = string.Empty;
    public int SemesterId { get; set; }
    public int TotalSessions { get; set; }
    public int AbsentCount { get; set; }
    public decimal AbsenceRate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class SaveAttendanceDto
{
    public List<AttendanceEntryDto> Records { get; set; } = new();
}

public class AttendanceEntryDto
{
    public int StudentId { get; set; }
    public bool? Attended { get; set; }
    public string? AbsenceReason { get; set; }
}

public class BatchScheduleResultDto
{
    public int CreatedCount { get; set; }
    public List<string> Skipped { get; set; } = new();
}
