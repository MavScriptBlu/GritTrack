namespace GritTrack.Services.Offline
{
    /// <summary>What one Sync did.</summary>
    public record SyncResult(int SentCount, int ProblemCount, int StillWaitingCount, bool StillOffline);

    /// <summary>
    /// The offline side of the course repository. PageModels use this to show
    /// the "waiting to sync" banner and to run Sync.
    /// </summary>
    public interface ISyncService
    {
        /// <summary>True when the last load couldn't reach the server and showed the saved copy.</summary>
        bool IsOffline { get; }

        /// <summary>How many changes are saved on the phone and not on the server yet.</summary>
        int PendingCount { get; }

        /// <summary>What the server said about changes it turned down, one line each.</summary>
        IReadOnlyList<string> Problems { get; }

        /// <summary>Raised when any of the above changes.</summary>
        event EventHandler? Changed;

        /// <summary>
        /// Sends the waiting changes, oldest first. safe to run again: whatever
        /// already went through is off the list.
        /// </summary>
        Task<SyncResult> SyncAsync();

        /// <summary>Throws away the changes the server turned down. gives back how many.</summary>
        Task<int> DiscardProblemsAsync();
    }
}
