using System.ComponentModel.DataAnnotations;

namespace GritTrack.Api.DTOs;

/// <summary>
/// What the client sends us to create or update a course.
/// No id, no timestamp, no calculated fields: those are server-side only.
/// </summary>
public class CourseRequestDto
{
    /// <summary>The course name, like "Data Structures". Required, 100 characters max.</summary>
    [Required(ErrorMessage = "Course name is required.")]
    [StringLength(100, ErrorMessage = "Course name can't be longer than 100 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>The course code, like "CS201". Required, 10 characters max, and no two courses can share one.</summary>
    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(10, ErrorMessage = "Course code can't be longer than 10 characters.")]
    public string CourseCode { get; set; } = string.Empty;

    /// <summary>Who teaches it. Optional.</summary>
    [StringLength(100, ErrorMessage = "Instructor name can't be longer than 100 characters.")]
    public string? Instructor { get; set; }

    /// <summary>How many credits the course is worth, 0 to 6.</summary>
    [Range(0.0, 6.0, ErrorMessage = "Credits has to be between 0 and 6.")]
    public double Credits { get; set; }

    /// <summary>The letter grade right now, like "A", "B+" or "C-".</summary>
    [Required(ErrorMessage = "Current grade is required.")]
    [StringLength(2, ErrorMessage = "Current grade should look like 'A', 'B+', 'C-', etc.")]
    // only real letter grades get through - length 2 alone let "ZZ" slide
    [RegularExpression(@"^([Aa]-?|[B-Db-d][+-]?|[Ff])$", ErrorMessage = "Current grade should look like 'A', 'B+', 'C-', etc.")]
    public string CurrentGrade { get; set; } = string.Empty;
}
