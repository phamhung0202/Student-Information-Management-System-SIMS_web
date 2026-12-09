using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Lecturer,Student")]
public class SemestersController : ControllerBase
{
    private readonly IAdminActions _adminActions;

    public SemestersController(IAdminActions adminActions)
    {
        _adminActions = adminActions;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SemesterDto>>> GetAll()
    {
        var semesters = await _adminActions.GetAllSemestersAsync();
        return Ok(semesters);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SemesterDto>> GetById(int id)
    {
        var semester = await _adminActions.GetSemesterByIdAsync(id);
        if (semester == null)
            return NotFound(new { message = $"Semester with ID {id} was not found." });

        return Ok(semester);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SemesterDto>> Create([FromBody] CreateSemesterDto dto)
    {
        var created = await _adminActions.CreateSemesterAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.SemesterId }, created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SemesterDto>> Update(int id, [FromBody] UpdateSemesterDto dto)
    {
        var updated = await _adminActions.UpdateSemesterAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _adminActions.DeleteSemesterAsync(id);
        if (!result)
            return NotFound(new { message = $"Semester with ID {id} was not found." });

        return NoContent();
    }
}
