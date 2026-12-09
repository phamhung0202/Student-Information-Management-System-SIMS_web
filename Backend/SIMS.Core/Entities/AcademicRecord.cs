namespace SIMS.Core.Entities;

public class AcademicRecord
{
    public int RecordId { get; set; }
    public int EnrollmentId { get; set; }
    public string AssessmentName { get; set; } = "Final"; // Standardized to "Final"
    public decimal? Grade { get; set; } // Single final score on 10-point scale (null if not graded yet)
    public string? Comment { get; set; } // Optional lecturer comment
    public string Result { get; set; } = "Studying"; // "Passed" (>= 5.0), "Not Passed" (< 5.0), or "Studying" (null grade)

    // Navigation property
    public virtual Enrollment Enrollment { get; set; } = null!;
}
