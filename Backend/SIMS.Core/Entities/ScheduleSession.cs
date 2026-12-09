namespace SIMS.Core.Entities;

public class ScheduleSession
{
    public int Id { get; set; }
    public int ClassId { get; set; }
    public int ClassCourseId { get; set; }
    public int SemesterId { get; set; }
    public int RoomId { get; set; }
    public DateTime SessionDate { get; set; }
    public int Slot { get; set; }

    public virtual ClassEntity Class { get; set; } = null!;
    public virtual ClassCourse ClassCourse { get; set; } = null!;
    public virtual Semester Semester { get; set; } = null!;
    public virtual Room Room { get; set; } = null!;
    public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
}
