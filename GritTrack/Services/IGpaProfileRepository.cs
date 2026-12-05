namespace GritTrack.Services
{
    /// <summary>
    /// Holds a student's starting GPA: whatever GPA they already had before using GritTrack.
    /// separate from ICourseRepository since it's a different kind of data, same swap-it-out-later idea though.
    /// </summary>
    public interface IGpaProfileRepository
    {
        /// <summary>Loads the saved starting GPA (0/0 if none is set yet).</summary>
        Task<GpaProfile> GetProfileAsync();

        /// <summary>Saves the starting GPA so the GPA math can blend it in.</summary>
        Task SaveProfileAsync(GpaProfile profile);
    }

    /// <summary>A starting GPA and how many credits it's based on.</summary>
    public class GpaProfile
    {
        /// <summary>The GPA the student came in with.</summary>
        public double StartingGpa { get; set; }

        /// <summary>How many credits that starting GPA covers, so it gets weighted right.</summary>
        public double StartingCredits { get; set; }
    }
}
