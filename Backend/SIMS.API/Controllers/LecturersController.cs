using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class LecturersController : ControllerBase
{
    private readonly IAdminActions _adminActions;

    public LecturersController(IAdminActions adminActions)
    {
        _adminActions = adminActions;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<LecturerDto>>> GetLecturers(
        [FromQuery] string? searchTerm,
        [FromQuery] string? department,
        [FromQuery] string? sortBy = "FullName",
        [FromQuery] bool isDescending = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminActions.GetLecturersPagedAsync(
            searchTerm, department, sortBy, isDescending, pageNumber, pageSize);
        return Ok(result);
    }

    [HttpGet("all")]
    public async Task<ActionResult<IEnumerable<LecturerDto>>> GetAllLecturers()
    {
        var result = await _adminActions.GetAllLecturersAsync();
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LecturerDto>> GetLecturerById(int id)
    {
        var lecturer = await _adminActions.GetLecturerByIdAsync(id);
        if (lecturer == null)
            return NotFound(new { message = $"Lecturer with ID {id} was not found." });

        return Ok(lecturer);
    }

    [HttpPost]
    public async Task<ActionResult<LecturerDto>> CreateLecturer([FromBody] CreateLecturerDto dto)
    {
        var lecturer = await _adminActions.CreateLecturerAsync(dto);
        return CreatedAtAction(nameof(GetLecturerById), new { id = lecturer.PersonId }, lecturer);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<LecturerDto>> UpdateLecturer(int id, [FromBody] UpdateLecturerDto dto)
    {
        var updated = await _adminActions.UpdateLecturerAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteLecturer(int id)
    {
        var success = await _adminActions.DeleteLecturerAsync(id);
        if (!success)
            return NotFound(new { message = $"Lecturer with ID {id} was not found." });

        return Ok(new { message = "Lecturer deleted successfully." });
    }

    [HttpPost("{id}/assign-courses")]
    public async Task<IActionResult> AssignCourses(int id, [FromBody] AssignCoursesToLecturerDto dto)
    {
        await _adminActions.AssignCoursesToLecturerAsync(id, dto.CourseIds);
        return Ok(new { message = "Course assigned to lecturer successfully." });
    }
}
