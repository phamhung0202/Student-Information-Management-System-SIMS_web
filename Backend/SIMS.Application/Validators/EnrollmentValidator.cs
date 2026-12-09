using SIMS.Application.DTOs;

namespace SIMS.Application.Validators;

public class EnrollmentValidator : IValidator<CreateEnrollmentDto>
{
    public ValidationResult Validate(CreateEnrollmentDto model)
    {
        var result = new ValidationResult();

        if (model.StudentId <= 0)
            result.AddError("Invalid student ID.");

        if (model.CourseId <= 0)
            result.AddError("Invalid course ID.");

        if (string.IsNullOrWhiteSpace(model.ClassName))
            result.AddError("Class code / name is required.");

        if (string.IsNullOrWhiteSpace(model.Semester))
            result.AddError("Semester is required.");
        else
        {
            var sem = model.Semester.Trim();
            if (sem != "Spring" && sem != "Summer" && sem != "Fall")
                result.AddError("Semester must be Spring, Summer, or Fall.");
        }

        return result;
    }
}
