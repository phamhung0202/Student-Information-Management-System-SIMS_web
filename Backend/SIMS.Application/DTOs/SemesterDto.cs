namespace SIMS.Application.DTOs;

public class SemesterDto
{
    public int SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string TermStatus { get; set; } = "Upcoming";
    public string DisplayName => $"{SemesterName} {AcademicYear}".Trim();
}

public class CreateSemesterDto
{
    public string SemesterName { get; set; } = string.Empty; // "Spring", "Summer", "Fall"
    public string AcademicYear { get; set; } = string.Empty; // e.g. "2026"
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string TermStatus { get; set; } = "Upcoming";
}

public class UpdateSemesterDto
{
    public string SemesterName { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string TermStatus { get; set; } = "Upcoming";
}
