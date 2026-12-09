using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/student")] // Also map to /api/student for clean REST routing
[Authorize(Roles = "Student")]
public class StudentPortalController : ControllerBase
{
    private readonly IStudentActions _studentActions;

    public StudentPortalController(IStudentActions studentActions)
    {
        _studentActions = studentActions;
    }

    private int GetCurrentStudentPersonId()
    {
        var claim = User.FindFirst("PersonId")?.Value;
        if (int.TryParse(claim, out var personId))
            return personId;

        throw new UnauthorizedAccessException("Unable to identify the student from the current session.");
    }

    [HttpGet("profile")]
    public async Task<ActionResult<StudentDto>> GetProfile()
    {
        var personId = GetCurrentStudentPersonId();
        var profile = await _studentActions.GetStudentProfileAsync(personId);
        if (profile == null)
            return NotFound(new { message = "Student profile was not found." });

        return Ok(profile);
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IEnumerable<EnrollmentDto>>> GetEnrolledCourses()
    {
        var personId = GetCurrentStudentPersonId();
        var enrollments = await _studentActions.GetEnrolledCoursesAsync(personId);
        return Ok(enrollments);
    }

    [HttpGet("records")]
    [HttpGet("grades")]
    public async Task<ActionResult<IEnumerable<AcademicRecordDto>>> GetGrades()
    {
        var personId = GetCurrentStudentPersonId();
        var records = await _studentActions.GetPersonalAcademicRecordsAsync(personId);
        return Ok(records);
    }
}
