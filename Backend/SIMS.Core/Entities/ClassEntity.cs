namespace SIMS.Core.Entities;

public class ClassEntity
{
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty; // e.g. "SE0101", "SCT0101"
    public string ClassName { get; set; } = string.Empty; // e.g. "Class SE0101"
    public string Major { get; set; } = string.Empty; // e.g. "Software Engineering"
    public string CohortCode { get; set; } = "01"; // "01", "02"
    public int? SemesterId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Semester? Semester { get; set; }
    public virtual ICollection<ClassStudent> ClassStudents { get; set; } = new List<ClassStudent>();
    public virtual ICollection<ClassCourse> ClassCourses { get; set; } = new List<ClassCourse>();
    public virtual ICollection<ScheduleSession> ScheduleSessions { get; set; } = new List<ScheduleSession>();
}
