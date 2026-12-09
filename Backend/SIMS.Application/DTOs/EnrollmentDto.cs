namespace SIMS.Application.DTOs;

public class EnrollmentDto
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string Semester { get; set; } = "Spring";
    public string AcademicTerm { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public string? LecturerName { get; set; }
    
    // Single consolidated grade details
    public decimal? FinalGrade { get; set; }
    public string? Comment { get; set; }
    public string Status { get; set; } = "Studying"; // "Passed", "Not Passed", "Studying"
}

public class CreateEnrollmentDto
{
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string Semester { get; set; } = "Spring";
}
