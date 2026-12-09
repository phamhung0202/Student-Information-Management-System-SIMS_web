namespace SIMS.Application.DTOs;

public class StudentDto
{
    public int PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string AcademicProgram { get; set; } = string.Empty;
    public int EnrolledCoursesCount { get; set; }
    public bool HasUserAccount { get; set; }
    public string? Username { get; set; }

    // Account credentials feedback when newly created
    public string? GeneratedPassword { get; set; }
}

public class CreateStudentDto
{
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; } // Optional: auto-generated if omitted or empty
    public string? StudentNumber { get; set; } // Optional: auto-generated (BSxxxx) if omitted or empty
    public string AcademicProgram { get; set; } = string.Empty;
    public string? InitialPassword { get; set; } // Optional
}

public class UpdateStudentDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string AcademicProgram { get; set; } = string.Empty;
}
