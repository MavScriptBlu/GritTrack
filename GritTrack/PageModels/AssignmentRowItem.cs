using GritTrack.Models;

namespace GritTrack.PageModels
{
    /// <summary>
    /// One assignment on the course page. Wraps the plain Assignment so the
    /// screen updates when its photo, reminder or done state changes.
    /// </summary>
    public class AssignmentRowItem : BaseViewModel
    {
        // same mint, pink and butter as the GPA status cards, so the colors mean the same thing everywhere
        private static readonly Color DoneColor = Color.FromArgb("#9fe0bd");
        private static readonly Color OverdueColor = Color.FromArgb("#f6adbf");
        private static readonly Color DueSoonColor = Color.FromArgb("#f2e3a6");

        private readonly Func<string, string> _photoPathFor;

        /// <summary>Takes the assignment to show, plus a way to turn its photo file name into a full path.</summary>
        public AssignmentRowItem(Assignment assignment, Func<string, string> photoPathFor)
        {
            Assignment = assignment;
            _photoPathFor = photoPathFor;
        }

        /// <summary>The real assignment underneath. Change this, then call Refresh.</summary>
        public Assignment Assignment { get; }

        /// <summary>The assignment's name.</summary>
        public string Title => Assignment.Title;

        /// <summary>"Due Mon, Dec 8" style line.</summary>
        public string DueText => $"Due {Assignment.DueDate:ddd, MMM d}";

        /// <summary>"25 pts" style line.</summary>
        public string PointsText => $"{Assignment.PointsPossible:0.##} pts";

        /// <summary>The little tag on the row: Done, Overdue, Due soon, or nothing.</summary>
        public string StatusText =>
            Assignment.IsCompleted ? "Done"
            : Assignment.IsOverdue ? "Overdue"
            : Assignment.IsDueSoon ? "Due soon"
            : string.Empty;

        /// <summary>True when there's a tag to show, so an empty one doesn't take up room.</summary>
        public bool HasStatus => StatusText.Length > 0;

        /// <summary>The tag's color, matching its status.</summary>
        public Color StatusColor =>
            Assignment.IsCompleted ? DoneColor
            : Assignment.IsOverdue ? OverdueColor
            : DueSoonColor;

        /// <summary>True when a photo is attached.</summary>
        public bool HasPhoto => Assignment.HasPhoto;

        /// <summary>The opposite, so the "add photo" button can show without a converter.</summary>
        public bool HasNoPhoto => !Assignment.HasPhoto;

        /// <summary>Full path on this device, or null when there's no photo.</summary>
        public string? PhotoPath => Assignment.HasPhoto ? _photoPathFor(Assignment.PhotoFileName!) : null;

        /// <summary>True when a due date reminder is set.</summary>
        public bool ReminderOn => Assignment.ReminderOn;

        /// <summary>The reminder button's words, so you can tell if it's on before you tap it.</summary>
        public string ReminderButtonText => Assignment.ReminderOn ? "Reminder Is On (tap to turn off)" : "Remind Me Before It's Due";

        /// <summary>The done button's words, flipping between "Mark Done" and "Mark Not Done".</summary>
        public string DoneButtonText => Assignment.IsCompleted ? "Mark Not Done" : "Mark Done";

        /// <summary>
        /// Call after changing the Assignment so every label catches up.
        /// An empty name means "everything changed".
        /// </summary>
        public void Refresh() => OnPropertyChanged(string.Empty);
    }
}
