namespace SIMS.Application.DTOs;

public class CourseDto
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";
    public int? LecturerId { get; set; }
    public string? LecturerName { get; set; }
    public int EnrolledStudentsCount { get; set; }
}

public class CreateCourseDto
{
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";
    public int? LecturerId { get; set; }
}

public class UpdateCourseDto
{
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Major { get; set; } = "Software Engineering";
    public int? LecturerId { get; set; }
}
