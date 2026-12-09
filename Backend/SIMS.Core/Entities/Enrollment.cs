namespace SIMS.Core.Entities;

public class Enrollment
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public string ClassName { get; set; } = string.Empty; // e.g. "SE08201", "CS101.01"
    public string Semester { get; set; } = "Spring"; // Fixed set: "Spring", "Summer", "Fall"
    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual Student Student { get; set; } = null!;
    public virtual Course Course { get; set; } = null!;

    // Navigation property: One Enrollment has AcademicRecords (simplified to 1 record with single score & comment)
    public virtual ICollection<AcademicRecord> AcademicRecords { get; set; } = new List<AcademicRecord>();
}
