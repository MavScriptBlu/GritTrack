using GritTrack.Api.Configuration;
using GritTrack.Api.DTOs;
using GritTrack.Api.Models;
using GritTrack.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GritTrack.Api.Controllers;

/// <summary>
/// Create, read, update and delete for courses, the bread and butter of GritTrack.
/// You have to be signed in, and you only ever get your own.
/// Thin controller pattern: just maps HTTP to service calls, nothing fancy.
/// </summary>
[ApiController]
[Route("api/courses")]
[Authorize(Policy = AuthPolicies.SignedIn)]
public class CoursesController : ControllerBase
{
    // /* ---------- setup ---------- */

    private readonly ICourseService _service;

    /// <summary>Gets the course service handed in by the app. All the real rules live there.</summary>
    public CoursesController(ICourseService service)
    {
        _service = service;
    }

    // /* ---------- reads ---------- */

    /// <summary>GET /api/courses or GET /api/courses?grade=A. The filter is optional.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetAll(
        [FromQuery] string? grade, CancellationToken cancellationToken)
    {
        List<Course> courses = await _service.GetCoursesAsync(grade, cancellationToken);
        return Ok(courses.Select(ToResponseDto));
    }

    /// <summary>GET /api/courses/42. Fetch one course by id, 404 if it's not there.</summary>
    [HttpGet("{id:int}", Name = nameof(GetById))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        Course? course = await _service.GetCourseByIdAsync(id, cancellationToken);
        return course is null ? NotFound() : Ok(ToResponseDto(course));
    }

    // /* ---------- writes ---------- */

    /// <summary>POST /api/courses. Create a new course, 409 if you already have that course code.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseResponseDto>> Create(
        CourseRequestDto request, CancellationToken cancellationToken)
    {
        (SaveCourseOutcome outcome, Course? course) = await _service.CreateCourseAsync(request, cancellationToken);

        return outcome switch
        {
            SaveCourseOutcome.DuplicateCourseCode => DuplicateCourseCodeProblem(request.CourseCode),
            SaveCourseOutcome.Created => CreatedAtAction(nameof(GetById), new { id = course!.Id }, ToResponseDto(course)),
            _ => throw new InvalidOperationException($"Unexpected create outcome: {outcome}.")
        };
    }

    /// <summary>PUT /api/courses/42. Update an existing course, 404 if it's gone, 409 if the code is taken by another one of yours.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseResponseDto>> Update(
        int id, CourseRequestDto request, CancellationToken cancellationToken)
    {
        (SaveCourseOutcome outcome, Course? course) = await _service.UpdateCourseAsync(id, request, cancellationToken);

        return outcome switch
        {
            SaveCourseOutcome.NotFound => NotFound(),
            SaveCourseOutcome.DuplicateCourseCode => DuplicateCourseCodeProblem(request.CourseCode),
            SaveCourseOutcome.Updated => Ok(ToResponseDto(course!)),
            _ => throw new InvalidOperationException($"Unexpected update outcome: {outcome}.")
        };
    }

    /// <summary>DELETE /api/courses/42. Bye bye course. 204 when it's gone, 404 if it was never there.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        bool deleted = await _service.DeleteCourseAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    // /* ---------- helpers ---------- */

    /// <summary>The 409 response: you already have this course code.</summary>
    private ObjectResult DuplicateCourseCodeProblem(string courseCode) => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Duplicate course code",
        detail: $"A course with code '{courseCode}' already exists.");

    /// <summary>Maps the internal model to what the client sees. Keeps the database shape private.</summary>
    private static CourseResponseDto ToResponseDto(Course course) => new()
    {
        Id = course.Id,
        Name = course.Name,
        CourseCode = course.CourseCode,
        Instructor = course.Instructor,
        Credits = course.Credits,
        CurrentGrade = course.CurrentGrade,
        GradePoints = course.GradePoints,
        CreatedAt = course.CreatedAt
    };
}
