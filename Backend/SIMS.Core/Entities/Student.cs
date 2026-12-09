namespace SIMS.Core.Entities;

public class Student : Person
{
    public string StudentNumber { get; set; } = string.Empty;
    public string AcademicProgram { get; set; } = string.Empty;

    // Navigation property: One Student can have many Enrollments
    public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
