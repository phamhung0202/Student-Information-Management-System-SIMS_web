using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class CoursesController : ControllerBase
{
    private readonly IAdminActions _adminActions;

    public CoursesController(IAdminActions adminActions)
    {
        _adminActions = adminActions;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<CourseDto>>> GetCourses(
        [FromQuery] string? searchTerm,
        [FromQuery] string? sortBy = "CourseCode",
        [FromQuery] bool isDescending = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminActions.GetCoursesPagedAsync(
            searchTerm, sortBy, isDescending, pageNumber, pageSize);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CourseDto>> GetCourseById(int id)
    {
        var course = await _adminActions.GetCourseByIdAsync(id);
        if (course == null)
            return NotFound(new { message = $"Course with ID {id} was not found." });

        return Ok(course);
    }

    [HttpPost]
    public async Task<ActionResult<CourseDto>> CreateCourse([FromBody] CreateCourseDto dto)
    {
        var course = await _adminActions.CreateCourseAsync(dto);
        return CreatedAtAction(nameof(GetCourseById), new { id = course.CourseId }, course);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<CourseDto>> UpdateCourse(int id, [FromBody] UpdateCourseDto dto)
    {
        var updated = await _adminActions.UpdateCourseAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var success = await _adminActions.DeleteCourseAsync(id);
        if (!success)
            return NotFound(new { message = $"Course with ID {id} was not found." });

        return Ok(new { message = "Course deleted successfully." });
    }
}
