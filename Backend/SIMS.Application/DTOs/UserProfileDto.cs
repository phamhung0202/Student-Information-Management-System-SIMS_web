namespace SIMS.Application.DTOs;

public class UserProfileDto
{
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    // Student specific information
    public string? StudentNumber { get; set; }
    public string? AcademicProgram { get; set; }

    // Lecturer specific information
    public string? StaffNumber { get; set; }
    public string? Department { get; set; }

    // Admin specific information
    public string? AdminStaffNumber { get; set; }
}
