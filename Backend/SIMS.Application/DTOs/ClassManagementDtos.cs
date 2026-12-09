namespace SIMS.Application.DTOs;

public class CohortDto
{
    public int CohortId { get; set; }
    public string CohortCode { get; set; } = string.Empty; // "01", "02"
    public string CohortName { get; set; } = string.Empty; // e.g. "Cohort 01"
}

public class CreateCohortDto
{
    public string? CohortCode { get; set; } // Optional: auto-increment if omitted
    public string? CohortName { get; set; } // Optional: "Cohort {code}"
}

public class ClassDto
{
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty; // e.g. "SE0101"
    public string ClassName { get; set; } = string.Empty; // e.g. "Class SE0101"
    public string Major { get; set; } = string.Empty;
    public string CohortCode { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int CourseCount { get; set; }
    public int? SemesterId { get; set; }
    public string? TermName { get; set; }
}

public class CreateClassDto
{
    public string Major { get; set; } = string.Empty; // e.g. "Software Engineering"
    public string CohortCode { get; set; } = "01"; // e.g. "01"
}

public class AssignClassTermDto
{
    public int SemesterId { get; set; }
}

public class ClassStudentDto
{
    public int ClassStudentId { get; set; }
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AcademicProgram { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
}

public class AddStudentsToClassDto
{
    public List<int> StudentIds { get; set; } = new();
}

public class TransferStudentClassDto
{
    public int StudentId { get; set; }
    public int TargetClassId { get; set; }
}

public class ClassCourseDto
{
    public int ClassCourseId { get; set; }
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Semester { get; set; } = "Spring";
    public int? SemesterId { get; set; }
    public string? TermName { get; set; }
    public int? LecturerId { get; set; }
    public string? LecturerName { get; set; }
    public int EnrolledStudentsCount { get; set; }
}

public class AssignClassCourseDto
{
    public int CourseId { get; set; }
    public string Semester { get; set; } = "Spring";
    public int? LecturerId { get; set; }
}

public class StudentGradeDetailDto
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public decimal? FinalScore { get; set; }
    public string? Comment { get; set; }
    public string Status { get; set; } = "Studying";
}
