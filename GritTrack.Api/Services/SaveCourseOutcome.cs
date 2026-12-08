namespace GritTrack.Api.Services;

/// <summary>What happened when the service tried to save a course. The controller turns this into the right HTTP status (the service never picks one).</summary>
public enum SaveCourseOutcome
{
    /// <summary>The new course got saved. The controller sends 201.</summary>
    Created,

    /// <summary>The course got changed. The controller sends 200.</summary>
    Updated,

    /// <summary>Another course already has that code. The controller sends 409.</summary>
    DuplicateCourseCode,

    /// <summary>No course has that id. The controller sends 404.</summary>
    NotFound
}
