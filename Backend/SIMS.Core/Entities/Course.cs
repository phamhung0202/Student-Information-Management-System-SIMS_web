namespace SIMS.Core.Entities;

public class Course
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";

    // Optional Lecturer assignment for course delivery
    public int? LecturerId { get; set; }
    public virtual Lecturer? Lecturer { get; set; }

    // Navigation property: One Course can have many Enrollments
    public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
