using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class EnrollmentsController : ControllerBase
{
    private readonly IAdminActions _adminActions;

    public EnrollmentsController(IAdminActions adminActions)
    {
        _adminActions = adminActions;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<EnrollmentDto>>> GetEnrollments(
        [FromQuery] int? studentId,
        [FromQuery] int? courseId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminActions.GetEnrollmentsPagedAsync(
            studentId, courseId, pageNumber, pageSize);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<EnrollmentDto>> AssignStudent([FromBody] CreateEnrollmentDto dto)
    {
        var enrollment = await _adminActions.AssignStudentToCourseAsync(dto);
        return Ok(enrollment);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveEnrollment(int id)
    {
        var success = await _adminActions.RemoveStudentFromCourseAsync(id);
        if (!success)
            return NotFound(new { message = $"Enrollment record with ID {id} was not found." });

        return Ok(new { message = "Enrollment canceled successfully." });
    }
}
