using GritTrack.Services.Api;

namespace GritTrack.PageModels
{
    /// <summary>
    /// Feeds the Shell, so the flyout title isn't typed into XAML.
    /// Shows who is signed in once someone has logged in.
    /// </summary>
    public class AppShellViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;

        /// <summary>Listens for sign in changes and tries to bring back last time's login.</summary>
        public AppShellViewModel(IAuthService authService)
        {
            _authService = authService;
            _authService.SignInChanged += (_, _) => OnPropertyChanged(nameof(FlyoutTitle));

            // pick up a login saved from last time; the title updates when it lands
            _ = _authService.RestoreAsync();
        }

        /// <summary>"Grit Track", plus the front half of their email when someone is signed in. The whole thing won't fit on a tab.</summary>
        public string FlyoutTitle => _authService.IsSignedIn
            ? $"Grit Track ({_authService.Email.Split('@')[0]})"
            : "Grit Track";
    }
}
