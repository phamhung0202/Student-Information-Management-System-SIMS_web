namespace SIMS.Application.DTOs;

public class AcademicRecordDto
{
    public int RecordId { get; set; }
    public int EnrollmentId { get; set; }
    public string AssessmentName { get; set; } = "Final";
    public decimal? Grade { get; set; }
    public string? Comment { get; set; }
    public string Result { get; set; } = "Studying"; // "Passed", "Not Passed", "Studying"
}

public class SubmitGradeDto
{
    public int EnrollmentId { get; set; }
    public decimal? Grade { get; set; } // 0 - 10, or null
    public string? Comment { get; set; }
}

public class CreateAcademicRecordDto
{
    public int EnrollmentId { get; set; }
    public string AssessmentName { get; set; } = "Final";
    public decimal? Grade { get; set; }
    public string? Comment { get; set; }
    public string Result { get; set; } = "Studying";
}

public class UpdateAcademicRecordDto
{
    public string AssessmentName { get; set; } = "Final";
    public decimal? Grade { get; set; }
    public string? Comment { get; set; }
    public string Result { get; set; } = "Studying";
}
