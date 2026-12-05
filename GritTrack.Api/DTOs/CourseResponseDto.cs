namespace GritTrack.Api.DTOs;

/// <summary>
/// What we send back to the client.
/// Includes everything: id, timestamps, calculated GPA points, the works.
/// </summary>
public class CourseResponseDto
{
    /// <summary>The course id the server handed out.</summary>
    public int Id { get; set; }

    /// <summary>The course name, like "Data Structures".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The course code, like "CS201".</summary>
    public string CourseCode { get; set; } = string.Empty;

    /// <summary>Who teaches it, or null if nobody was entered.</summary>
    public string? Instructor { get; set; }

    /// <summary>How many credits the course is worth.</summary>
    public double Credits { get; set; }

    /// <summary>The letter grade right now.</summary>
    public string CurrentGrade { get; set; } = string.Empty;

    /// <summary>The GPA points that grade is worth (A = 4.0 and so on).</summary>
    public double GradePoints { get; set; }

    /// <summary>When the course was first saved (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
