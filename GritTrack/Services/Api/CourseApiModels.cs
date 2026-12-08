using GritTrack.Models;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// What we send to POST/PUT /api/courses. only the fields the API accepts:
    /// no id, no grade points (the server works those out).
    /// </summary>
    public class CourseRequest
    {
        /// <summary>The course's full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>The short code, like the one on your schedule.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Who teaches it, or null when it's left blank.</summary>
        public string? Instructor { get; set; }

        /// <summary>How many credits the course is worth.</summary>
        public double Credits { get; set; }

        /// <summary>The letter grade right now.</summary>
        public string CurrentGrade { get; set; } = string.Empty;

        /// <summary>Copies the fields the API wants off a Course. a blank instructor goes out as null.</summary>
        public static CourseRequest From(Course course) => new()
        {
            Name = course.Name,
            CourseCode = course.CourseCode,
            Instructor = string.IsNullOrWhiteSpace(course.Instructor) ? null : course.Instructor,
            Credits = course.Credits,
            CurrentGrade = course.CurrentGrade
        };
    }

    /// <summary>What the API sends back for a course.</summary>
    public class CourseResponse
    {
        /// <summary>The ID the server gave the course.</summary>
        public int Id { get; set; }

        /// <summary>The course's full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>The short course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Who teaches it, if anyone was entered.</summary>
        public string? Instructor { get; set; }

        /// <summary>How many credits the course is worth.</summary>
        public double Credits { get; set; }

        /// <summary>The letter grade right now.</summary>
        public string CurrentGrade { get; set; } = string.Empty;

        /// <summary>The grade points the server worked out from the letter grade.</summary>
        public double GradePoints { get; set; }

        /// <summary>Turns the server's answer into the app's own Course.</summary>
        public Course ToCourse() => new()
        {
            ID = Id,
            Name = Name,
            CourseCode = CourseCode,
            Instructor = Instructor ?? string.Empty,
            Credits = Credits,
            CurrentGrade = CurrentGrade,
            GradePoints = GradePoints
        };
    }

    /// <summary>What we send to POST /api/auth/login.</summary>
    public class LoginRequest
    {
        /// <summary>The user name typed on the login page.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>The password typed on the login page. only ever sent, never saved.</summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>What POST /api/auth/login sends back when the login works.</summary>
    public class LoginResponse
    {
        /// <summary>The login token to send with writes.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>When the token runs out, in UTC.</summary>
        public DateTime ExpiresAtUtc { get; set; }
    }
}
