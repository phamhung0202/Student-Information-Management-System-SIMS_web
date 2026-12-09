namespace SIMS.Core.Entities;

public class ClassCourse
{
    public int ClassCourseId { get; set; }
    public int ClassId { get; set; }
    public int CourseId { get; set; }
    public string Semester { get; set; } = "Spring";
    public int? LecturerId { get; set; }
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;

    public virtual ClassEntity Class { get; set; } = null!;
    public virtual Course Course { get; set; } = null!;
    public virtual Lecturer? Lecturer { get; set; }
}
