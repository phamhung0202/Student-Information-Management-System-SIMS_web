using System.Text.RegularExpressions;
using SIMS.Application.DTOs;

namespace SIMS.Application.Validators;

public class StudentValidator : IValidator<CreateStudentDto>
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public ValidationResult Validate(CreateStudentDto model)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(model.FullName))
            result.AddError("Full name is required.");
        else if (model.FullName.Length < 2 || model.FullName.Length > 150)
            result.AddError("Full name must be between 2 and 150 characters.");

        if (!string.IsNullOrWhiteSpace(model.Email) && !EmailRegex.IsMatch(model.Email))
            result.AddError("Email address is not in a valid format.");

        if (!string.IsNullOrWhiteSpace(model.StudentNumber) && (model.StudentNumber.Length < 3 || model.StudentNumber.Length > 50))
            result.AddError("Student ID must be between 3 and 50 characters.");

        if (string.IsNullOrWhiteSpace(model.AcademicProgram))
            result.AddError("Academic program / major is required.");
        else if (!SIMS.Core.Constants.StandardMajors.IsValid(model.AcademicProgram))
            result.AddError("Academic program / major must be one of the institution's five standard majors.");

        return result;
    }
}
