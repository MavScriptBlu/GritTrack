namespace GritTrack.Services
{
    /// <summary>
    /// Lets a PageModel move between pages and show a message without knowing anything
    /// about Shell or the Pages themselves. the PageModel just asks, ShellNavigationService does the actual Shell work.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>Goes to a route (see Routes), optionally handing data along.</summary>
        Task GoToAsync(string route, IDictionary<string, object>? parameters = null);

        /// <summary>Quick message with an OK button.</summary>
        Task ShowAlertAsync(string title, string message);
    }
}
