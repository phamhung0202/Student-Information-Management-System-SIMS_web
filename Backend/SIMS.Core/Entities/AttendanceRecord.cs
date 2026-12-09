namespace SIMS.Core.Entities;

public class AttendanceRecord
{
    public int Id { get; set; }
    public int ScheduleSessionId { get; set; }
    public int StudentId { get; set; }
    public bool? Attended { get; set; }
    public string? AbsenceReason { get; set; }

    public virtual ScheduleSession ScheduleSession { get; set; } = null!;
    public virtual Student Student { get; set; } = null!;
}
