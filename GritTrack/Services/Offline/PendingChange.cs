using GritTrack.Models;

namespace GritTrack.Services.Offline
{
    /// <summary>What kind of course change is waiting to go up to the server.</summary>
    public enum PendingChangeKind
    {
        Create,
        Update,
        Delete
    }

    /// <summary>
    /// One course change that couldn't reach the server yet. it sits in a
    /// file on the phone until Sync sends it.
    /// </summary>
    public class PendingChange
    {
        /// <summary>Whether this is a new course, an edit or a delete.</summary>
        public PendingChangeKind Kind { get; set; }

        /// <summary>
        /// The course as it should look after the change. a course that was
        /// created offline has a made-up negative ID until the server gives it a real one.
        /// </summary>
        public Course Course { get; set; } = new();

        /// <summary>
        /// Filled in when a sync tried this change and the server said no
        /// (like "that course code is already in use").
        /// </summary>
        public string? Problem { get; set; }
    }
}
