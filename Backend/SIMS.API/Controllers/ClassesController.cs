using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Infrastructure.Data;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ClassesController : ControllerBase
{
    private readonly IAdminActions _adminActions;
    private readonly SIMSDbContext _db;

    public ClassesController(IAdminActions adminActions, SIMSDbContext db)
    {
        _adminActions = adminActions;
        _db = db;
    }

    [HttpGet("cohorts")]
    public async Task<IActionResult> GetCohorts()
    {
        var cohorts = await _adminActions.GetAllCohortsAsync();
        return Ok(cohorts);
    }

    [HttpPost("cohorts")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCohort([FromBody] CreateCohortDto dto)
    {
        try
        {
            var cohort = await _adminActions.CreateCohortAsync(dto);
            return CreatedAtAction(nameof(GetCohorts), new { id = cohort.CohortId }, cohort);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetClasses([FromQuery] string? cohortCode, [FromQuery] string? major)
    {
        var classes = await _adminActions.GetAllClassesAsync();
        if (!string.IsNullOrWhiteSpace(cohortCode))
        {
            classes = classes.Where(c => c.CohortCode.Equals(cohortCode, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(major))
        {
            classes = classes.Where(c => c.Major.Equals(major, StringComparison.OrdinalIgnoreCase));
        }
        return Ok(classes);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetClassById(int id)
    {
        var cls = await _adminActions.GetClassByIdAsync(id);
        if (cls == null) return NotFound(new { message = "Class was not found." });
        return Ok(cls);
    }

    [HttpPut("{id:int}/term")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignTerm(int id, [FromBody] AssignClassTermDto dto)
    {
        var cls = await _db.Classes.FindAsync(id);
        if (cls == null) return NotFound(new { message = "Class was not found." });
        var term = await _db.Semesters.FindAsync(dto.SemesterId);
        if (term == null) return BadRequest(new { message = "Academic Term was not found." });
        if (await _db.ScheduleSessions.AnyAsync(session => session.ClassId == id && session.SemesterId != dto.SemesterId))
            return Conflict(new { message = "The class term cannot be changed because it has scheduled sessions." });
        cls.SemesterId = term.SemesterId;
        await _db.SaveChangesAsync();
        return Ok(new { cls.ClassId, cls.SemesterId, termName = $"{term.SemesterName} {term.AcademicYear}" });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateClass([FromBody] CreateClassDto dto)
    {
        try
        {
            var cls = await _adminActions.CreateClassAsync(dto);
            return CreatedAtAction(nameof(GetClassById), new { id = cls.ClassId }, cls);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteClass(int id)
    {
        var success = await _adminActions.DeleteClassAsync(id);
        if (!success) return NotFound(new { message = "Class was not found." });
        return Ok(new { message = "Class deleted successfully." });
    }

    [HttpGet("{id:int}/students")]
    public async Task<IActionResult> GetStudentsInClass(int id)
    {
        var students = await _adminActions.GetClassStudentsAsync(id);
        return Ok(students);
    }

    [HttpGet("{id:int}/candidate-students")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetCandidateStudents(int id)
    {
        try
        {
            var students = await _adminActions.GetCandidateStudentsForClassAsync(id);
            return Ok(students);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/students")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddStudentsToClass(int id, [FromBody] AddStudentsToClassDto dto)
    {
        try
        {
            var success = await _adminActions.AddStudentsToClassAsync(id, dto);
            if (!success) return BadRequest(new { message = "Unable to add student to class." });
            return Ok(new { message = "Student added to class successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}/students/{studentId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveStudentFromClass(int id, int studentId)
    {
        var success = await _adminActions.RemoveStudentFromClassAsync(id, studentId);
        if (!success) return BadRequest(new { message = "Unable to remove student from class." });
        return Ok(new { message = "Student removed from class successfully." });
    }

    [HttpPost("{id:int}/transfer-student")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> TransferStudent(int id, [FromBody] TransferStudentClassDto dto)
    {
        try
        {
            var success = await _adminActions.TransferStudentClassAsync(id, dto);
            if (!success) return BadRequest(new { message = "Unable to transfer student to another class." });
            return Ok(new { message = "Student transferred successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/courses")]
    public async Task<IActionResult> GetClassCourses(int id)
    {
        var courses = await _adminActions.GetClassCoursesAsync(id);
        return Ok(courses);
    }

    [HttpPost("{id:int}/courses")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignClassCourse(int id, [FromBody] AssignClassCourseDto dto)
    {
        try
        {
            var assigned = await _adminActions.AssignClassCourseAsync(id, dto);
            return Ok(assigned);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}/courses/{classCourseId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveClassCourse(int id, int classCourseId)
    {
        var success = await _adminActions.RemoveClassCourseAsync(id, classCourseId);
        if (!success) return BadRequest(new { message = "Unable to remove course from class." });
        return Ok(new { message = "Course removed from class successfully." });
    }
}
