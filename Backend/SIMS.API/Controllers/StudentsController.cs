using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class StudentsController : ControllerBase
{
    private readonly IAdminActions _adminActions;

    public StudentsController(IAdminActions adminActions)
    {
        _adminActions = adminActions;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<StudentDto>>> GetStudents(
        [FromQuery] string? searchTerm,
        [FromQuery] string? academicProgram,
        [FromQuery] string? sortBy = "StudentNumber",
        [FromQuery] bool isDescending = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminActions.GetStudentsPagedAsync(
            searchTerm, academicProgram, sortBy, isDescending, pageNumber, pageSize);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<StudentDto>> GetStudentById(int id)
    {
        var student = await _adminActions.GetStudentByIdAsync(id);
        if (student == null)
            return NotFound(new { message = $"Student with ID {id} was not found." });

        return Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentDto>> RegisterStudent([FromBody] CreateStudentDto dto)
    {
        var student = await _adminActions.RegisterStudentAsync(dto);
        return CreatedAtAction(nameof(GetStudentById), new { id = student.PersonId }, student);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<StudentDto>> UpdateStudent(int id, [FromBody] UpdateStudentDto dto)
    {
        var updated = await _adminActions.UpdateStudentAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var success = await _adminActions.DeleteStudentAsync(id);
        if (!success)
            return NotFound(new { message = $"Student with ID {id} was not found." });

        return Ok(new { message = "Student record deleted successfully." });
    }
}
