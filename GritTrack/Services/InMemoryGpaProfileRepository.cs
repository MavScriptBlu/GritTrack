using GritTrack.Services.Api;

namespace GritTrack.Services
{
    /// <summary>
    /// Stand-in storage for the starting GPA. Just holds it in memory for now, so it goes away when the app closes.
    /// Each account has its own, so the next person to sign in doesn't get somebody else's.
    /// Swapping it for real storage is a one-line change in MauiProgram.cs.
    /// </summary>
    public class InMemoryGpaProfileRepository : IGpaProfileRepository
    {
        private readonly IAuthService _authService;
        private readonly Dictionary<Guid, GpaProfile> _profiles = new();

        /// <summary>Dependency injection hands over the login, so this knows whose GPA to use.</summary>
        public InMemoryGpaProfileRepository(IAuthService authService)
        {
            _authService = authService;
        }

        // Guid.Empty stands for "nobody signed in"
        private Guid CurrentAccountId => _authService.AccountId ?? Guid.Empty;

        /// <summary>Hands back this account's starting GPA, or 0/0 when it hasn't set one.</summary>
        public Task<GpaProfile> GetProfileAsync()
            => Task.FromResult(_profiles.TryGetValue(CurrentAccountId, out GpaProfile? profile) ? profile : new GpaProfile());

        /// <summary>Swaps in the new starting GPA for this account (only lasts until the app closes).</summary>
        public Task SaveProfileAsync(GpaProfile profile)
        {
            _profiles[CurrentAccountId] = profile;
            return Task.CompletedTask;
        }
    }
}
