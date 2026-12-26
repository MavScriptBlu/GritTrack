namespace GritTrack.Api.Models;

/// <summary>
/// What gets stored in the database (or the JSON file).
/// Id and CreatedAt are server-controlled, clients can't touch them.
/// </summary>
public class Course
{
    /// <summary>Auto-generated when the course is first saved.</summary>
    public int Id { get; set; }

    /// <summary>The account this course belongs to. Null = made before accounts existed, or while login was off.</summary>
    public Guid? OwnerId { get; set; }

    /// <summary>The course name, like "Data Structures".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The course code, like "CS201". One person can't have it twice, but two people can both have it.</summary>
    public string CourseCode { get; set; } = string.Empty;

    /// <summary>Who teaches it. Optional.</summary>
    public string? Instructor { get; set; }

    /// <summary>How many credits it's worth, typically 1 to 4.</summary>
    public double Credits { get; set; }

    /// <summary>The letter grade right now: A, B+, C-, and so on.</summary>
    public string CurrentGrade { get; set; } = string.Empty;

    /// <summary>GPA points calculated from the grade.</summary>
    public double GradePoints { get; set; }

    /// <summary>Server timestamp (UTC) from when the course was created.</summary>
    public DateTime CreatedAt { get; set; }
}
