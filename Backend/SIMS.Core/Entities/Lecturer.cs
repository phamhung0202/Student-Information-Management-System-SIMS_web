namespace SIMS.Core.Entities;

public class Lecturer : Person
{
    public string StaffNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;

    // Navigation property: Courses taught by this lecturer
    public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
}
