using SIMS.Application.DTOs;

namespace SIMS.Application.Validators;

public class CourseValidator : IValidator<CreateCourseDto>
{
    public ValidationResult Validate(CreateCourseDto model)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(model.CourseName))
            result.AddError("Course name is required.");
        else if (model.CourseName.Length < 2 || model.CourseName.Length > 200)
            result.AddError("Course name must be between 2 and 200 characters.");

        if (string.IsNullOrWhiteSpace(model.CourseCode))
            result.AddError("Course code is required.");
        else if (model.CourseCode.Length < 2 || model.CourseCode.Length > 50)
            result.AddError("Course code must be between 2 and 50 characters.");

        if (string.IsNullOrWhiteSpace(model.Major))
            result.AddError("Major is required.");
        else if (!SIMS.Core.Constants.StandardMajors.IsValid(model.Major))
            result.AddError("Invalid major. Select one of the institution's five standard majors.");

        return result;
    }
}
