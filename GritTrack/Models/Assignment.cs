using System.Text.Json.Serialization;

namespace GritTrack.Models
{
    /// <summary>The kinds of work an assignment can be, so the list can show what it is at a glance.</summary>
    public enum AssignmentType
    {
        Homework,
        Quiz,
        Test,
        Project,
        Reading,
        Other
    }

    /// <summary>
    /// One piece of work inside a course: homework, a quiz, a test and so on.
    /// Holds the due date, the points, and whether it's done.
    /// </summary>
    public class Assignment
    {
        /// <summary>The assignment's own number, unique across the app.</summary>
        public int ID { get; set; }

        /// <summary>Which course this belongs to. Not saved in the file, the course it sits inside already says that.</summary>
        [JsonIgnore]
        public int CourseID { get; set; }

        /// <summary>The assignment's name, like "Chapter 4 quiz".</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>What kind of work it is (homework, quiz, test...).</summary>
        public AssignmentType Type { get; set; }
        /// <summary>When it's due.</summary>
        public DateTime DueDate { get; set; }
        /// <summary>The most points you could get on it.</summary>
        public double PointsPossible { get; set; }
        /// <summary>The points you actually got, or null when it isn't graded yet.</summary>
        public double? PointsEarned { get; set; }
        /// <summary>True once you mark it done.</summary>
        public bool IsCompleted { get; set; }
        /// <summary>About how many hours it'll take. Starts at 1 so it's never blank.</summary>
        public double EstimatedHours { get; set; } = 1.0;
        /// <summary>Anything extra you want to remember about it.</summary>
        public string Notes { get; set; } = string.Empty;

        /// <summary>
        /// File name of the attached photo (in the app's assignment-photos
        /// folder), or null when there isn't one.
        /// </summary>
        public string? PhotoFileName { get; set; }

        /// <summary>True when a due date reminder is set for this assignment.</summary>
        public bool ReminderOn { get; set; }

        /// <summary>True when a photo is attached, so the page knows to show it.</summary>
        [JsonIgnore]
        public bool HasPhoto => !string.IsNullOrEmpty(PhotoFileName);

        /// <summary>Not done and the due date already passed.</summary>
        [JsonIgnore]
        public bool IsOverdue => !IsCompleted && DueDate.Date < DateTime.Today;

        /// <summary>Not done, not late yet, but due in 3 days or less.</summary>
        [JsonIgnore]
        public bool IsDueSoon => !IsCompleted && !IsOverdue
            && (DueDate.Date - DateTime.Today).TotalDays <= 3;

        /// <summary>A short one line label, handy when looking at it in the debugger.</summary>
        public override string ToString() => $"{Title} ({Type}) due {DueDate:MM/dd}";
    }
}
