namespace SIMS.Core.Entities;

public class Semester
{
    public int SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty; // "Spring", "Summer", "Fall"
    public string AcademicYear { get; set; } = string.Empty; // "2026"
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string TermStatus { get; set; } = "Upcoming";
}
