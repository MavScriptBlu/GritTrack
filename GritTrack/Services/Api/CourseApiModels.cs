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

        /// <summary>The short course code, like CS-160.</summary>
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

    /// <summary>What we send to sign in (POST /api/auth/login) and to sign up (POST /api/auth/register).</summary>
    public class LoginRequest
    {
        /// <summary>The email typed on the page.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>The password typed on the page. only ever sent, never saved.</summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>What both of those send back when they work.</summary>
    public class LoginResponse
    {
        /// <summary>Which account this is.</summary>
        public Guid AccountId { get; set; }

        /// <summary>The email on the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>The login token to send with every request.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>When the token runs out, in UTC.</summary>
        public DateTime ExpiresAtUtc { get; set; }
    }
}
