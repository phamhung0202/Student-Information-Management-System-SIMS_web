using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Lecturer")]
public class LecturerController : ControllerBase
{
    private readonly ILecturerActions _lecturerActions;

    public LecturerController(ILecturerActions lecturerActions)
    {
        _lecturerActions = lecturerActions;
    }

    private int GetCurrentLecturerPersonId()
    {
        var claim = User.FindFirst("PersonId")?.Value;
        if (int.TryParse(claim, out var personId))
            return personId;

        throw new UnauthorizedAccessException("Unable to identify the lecturer from the current session.");
    }

    [HttpGet("profile")]
    public async Task<ActionResult<LecturerDto>> GetProfile()
    {
        var personId = GetCurrentLecturerPersonId();
        var profile = await _lecturerActions.GetLecturerProfileAsync(personId);
        if (profile == null)
            return NotFound(new { message = "Lecturer profile was not found." });

        return Ok(profile);
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetAssignedCourses()
    {
        var personId = GetCurrentLecturerPersonId();
        var courses = await _lecturerActions.GetAssignedCoursesAsync(personId);
        return Ok(courses);
    }

    [HttpGet("courses/{courseId}/students")]
    public async Task<ActionResult<IEnumerable<EnrollmentDto>>> GetStudentsInCourse(int courseId)
    {
        var personId = GetCurrentLecturerPersonId();
        var enrollments = await _lecturerActions.GetStudentsInCourseAsync(personId, courseId);
        return Ok(enrollments);
    }

    [HttpGet("class-courses")]
    public async Task<IActionResult> GetAssignedClassCourses()
    {
        var personId = GetCurrentLecturerPersonId();
        var classCourses = await _lecturerActions.GetAssignedClassCoursesAsync(personId);
        return Ok(classCourses);
    }

    [HttpGet("classes/{classCode}/courses/{courseId}/students")]
    public async Task<IActionResult> GetStudentsInClassCourse(string classCode, int courseId, [FromQuery] string semester)
    {
        var personId = GetCurrentLecturerPersonId();
        var students = await _lecturerActions.GetStudentsInClassCourseAsync(personId, classCode, courseId, semester);
        return Ok(students);
    }

    [HttpPost("submit-grade")]
    public async Task<ActionResult<EnrollmentDto>> SubmitGrade([FromBody] SubmitGradeDto dto)
    {
        var personId = GetCurrentLecturerPersonId();
        var enrollment = await _lecturerActions.SubmitStudentGradeAsync(personId, dto);
        return Ok(enrollment);
    }

    [HttpPost("grades")]
    public async Task<ActionResult<AcademicRecordDto>> RecordGrade([FromBody] CreateAcademicRecordDto dto)
    {
        var personId = GetCurrentLecturerPersonId();
        var record = await _lecturerActions.RecordAssessmentGradeAsync(personId, dto);
        return Ok(record);
    }

    [HttpPut("grades/{recordId}")]
    public async Task<ActionResult<AcademicRecordDto>> UpdateGrade(int recordId, [FromBody] UpdateAcademicRecordDto dto)
    {
        var personId = GetCurrentLecturerPersonId();
        var record = await _lecturerActions.UpdateAcademicRecordAsync(personId, recordId, dto);
        return Ok(record);
    }

    [HttpDelete("grades/{recordId}")]
    public async Task<IActionResult> DeleteGrade(int recordId)
    {
        var personId = GetCurrentLecturerPersonId();
        var success = await _lecturerActions.DeleteAcademicRecordAsync(personId, recordId);
        if (!success)
            return NotFound(new { message = $"Grade record with ID {recordId} was not found." });

        return Ok(new { message = "Grade record deleted successfully." });
    }
}
