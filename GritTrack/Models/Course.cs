using System.Text.Json.Serialization;

namespace GritTrack.Models
{
    /// <summary>
    /// One class you're taking: its name, code, teacher, credits, grade,
    /// and the list of assignments that go with it.
    /// </summary>
    public class Course
    {
        /// <summary>The course's own number, unique across the app.</summary>
        public int ID { get; set; }
        /// <summary>The full class name, like "Intro to Programming".</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>The short code, like "CS-160".</summary>
        public string CourseCode { get; set; } = string.Empty;
        /// <summary>Who teaches it.</summary>
        public string Instructor { get; set; } = string.Empty;
        /// <summary>How many credits it's worth. Bigger classes pull the GPA harder.</summary>
        public double Credits { get; set; }
        /// <summary>The letter grade right now.</summary>
        public string CurrentGrade { get; set; } = string.Empty; // letter grade, e.g. "A-"
        /// <summary>That letter grade as a number on the 4.0 scale.</summary>
        public double GradePoints { get; set; }                  // e.g. 3.7
        /// <summary>Every assignment in this class.</summary>
        public List<Assignment> Assignments { get; set; } = new();

        /// <summary>
        /// True while a change to this course is still waiting to be sent to
        /// the server. Never saved to a file, the sync queue sets it.
        /// </summary>
        [JsonIgnore]
        public bool IsPendingSync { get; set; }

        /// <summary>How many assignments are marked done, for the "3 of 7" line.</summary>
        [JsonIgnore]
        public int CompletedCount => Assignments.Count(assignment => assignment.IsCompleted);

        /// <summary>How many assignments there are in total.</summary>
        [JsonIgnore]
        public int TotalCount => Assignments.Count;

        /// <summary>"CS-160 - Intro to Programming" style label, handy in the debugger.</summary>
        public override string ToString() => $"{CourseCode} - {Name}";
    }

    /// <summary>
    /// Wrapper class that matches how the project already saves things as JSON:
    /// one outer object holding the course list.
    /// </summary>
    public class CoursesJson
    {
        /// <summary>All the saved courses.</summary>
        public List<Course> Courses { get; set; } = new();
    }
}
