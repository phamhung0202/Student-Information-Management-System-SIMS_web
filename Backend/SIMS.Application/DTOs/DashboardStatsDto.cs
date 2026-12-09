namespace SIMS.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalStudents { get; set; }
    public int TotalLecturers { get; set; }
    public int TotalCourses { get; set; }
    public int TotalEnrollments { get; set; }
    public IEnumerable<ProgramStudentCountDto> ProgramDistribution { get; set; } = new List<ProgramStudentCountDto>();
}

public class ProgramStudentCountDto
{
    public string Program { get; set; } = string.Empty;
    public int Count { get; set; }
}
