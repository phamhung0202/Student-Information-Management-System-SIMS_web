using SIMS.Application.DTOs;

namespace SIMS.Application.Validators;

public class SemesterValidator : IValidator<CreateSemesterDto>
{
    private static readonly string[] ValidSemesterNames = ["Spring", "Summer", "Fall", "Academic Year"];

    public ValidationResult Validate(CreateSemesterDto model)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(model.SemesterName))
            result.AddError("Semester name is required.");
        else if (!ValidSemesterNames.Any(n => string.Equals(n, model.SemesterName.Trim(), StringComparison.OrdinalIgnoreCase)))
            result.AddError("Semester name must be Spring, Summer, Fall, or Academic Year.");

        if (!new[] { "Upcoming", "In Progress", "Completed" }
            .Any(status => string.Equals(status, model.TermStatus, StringComparison.OrdinalIgnoreCase)))
            result.AddError("Term status must be Upcoming, In Progress, or Completed.");

        if (string.IsNullOrWhiteSpace(model.AcademicYear))
            result.AddError("Academic year is required.");

        if (model.StartDate == default)
            result.AddError("Start date is required.");

        if (model.EndDate == default)
            result.AddError("End date is required.");

        if (model.StartDate != default && model.EndDate != default && model.EndDate < model.StartDate)
            result.AddError("End date must be after the start date.");

        return result;
    }
}
