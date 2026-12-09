using System.Text.RegularExpressions;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Application.Validators;

public class LecturerValidator : IValidator<CreateLecturerDto>
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public ValidationResult Validate(CreateLecturerDto dto)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(dto.FullName))
            result.AddError("Lecturer name is required.");
        else if (dto.FullName.Trim().Length < 2 || dto.FullName.Trim().Length > 100)
            result.AddError("Lecturer name must be between 2 and 100 characters.");

        if (!string.IsNullOrWhiteSpace(dto.StaffNumber) && (dto.StaffNumber.Trim().Length < 3 || dto.StaffNumber.Trim().Length > 20))
            result.AddError("Lecturer ID must be between 3 and 20 characters.");

        if (!string.IsNullOrWhiteSpace(dto.Email) && !EmailRegex.IsMatch(dto.Email.Trim()))
            result.AddError("Email address is not in a valid format.");

        if (string.IsNullOrWhiteSpace(dto.Department))
            result.AddError("Department is required.");
        else if (!SIMS.Core.Constants.StandardMajors.IsValid(dto.Department))
            result.AddError("Teaching major must be one of the institution's five standard majors.");

        return result;
    }
}
