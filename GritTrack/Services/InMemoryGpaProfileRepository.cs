namespace GritTrack.Services
{
    /// <summary>
    /// Stand-in storage for the starting GPA. Just holds it in memory for now, so it goes away when the app closes.
    /// Swapping it for real storage is a one-line change in MauiProgram.cs.
    /// </summary>
    public class InMemoryGpaProfileRepository : IGpaProfileRepository
    {
        // starts at 0/0, meaning "no starting GPA set yet"
        private GpaProfile _profile = new GpaProfile { StartingGpa = 0, StartingCredits = 0 };

        /// <summary>Hands back whatever starting GPA is in memory right now.</summary>
        public Task<GpaProfile> GetProfileAsync() => Task.FromResult(_profile);

        /// <summary>Swaps in the new starting GPA (only lasts until the app closes).</summary>
        public Task SaveProfileAsync(GpaProfile profile)
        {
            _profile = profile;
            return Task.CompletedTask;
        }
    }
}
