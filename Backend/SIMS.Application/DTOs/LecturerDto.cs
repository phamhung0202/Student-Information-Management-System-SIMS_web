namespace SIMS.Application.DTOs;

public class LecturerDto
{
    public int PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StaffNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int AssignedCoursesCount { get; set; }
    public List<CourseDto> AssignedCourses { get; set; } = new();

    // Account credentials feedback when newly created
    public string? GeneratedPassword { get; set; }
    public bool HasUserAccount { get; set; }
    public string? Username { get; set; }
}

public class CreateLecturerDto
{
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; } // Optional: auto-generated if omitted or empty
    public string? StaffNumber { get; set; } // Optional: auto-generated (LECxxxx) if omitted or empty
    public string Department { get; set; } = string.Empty;
}

public class UpdateLecturerDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StaffNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

public class AssignCoursesToLecturerDto
{
    public List<int> CourseIds { get; set; } = new();
}
