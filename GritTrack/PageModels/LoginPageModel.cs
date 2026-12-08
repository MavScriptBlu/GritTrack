using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The sign-in screen. Opens when a save or delete needs a login (and it carries
    /// on after signing in), or from the "Sign in" button in the top bar.
    /// </summary>
    public class LoginPageModel : BaseViewModel
    {
        // /* ---------- services and setup ---------- */

        private readonly IAuthService _authService;
        private readonly INavigationService _navigation;

        /// <summary>Takes the login and navigation services and wires up the two buttons.</summary>
        public LoginPageModel(IAuthService authService, INavigationService navigation)
        {
            _authService = authService;
            _navigation = navigation;

            // Sign In and Try Again run the same code
            SignInCommand = new RelayCommand(() => _ = SignInAsync());
            CancelCommand = new RelayCommand(() => _ = CancelAsync());
        }

        // /* ---------- the two boxes ---------- */

        // typing in a box wipes that box's error, same as the course form
        private string _userName = string.Empty;
        /// <summary>What's typed in the user name box.</summary>
        public string UserName
        {
            get => _userName;
            set
            {
                if (SetProperty(ref _userName, value))
                    UserNameError = string.Empty;
            }
        }

        private string _userNameError = string.Empty;
        /// <summary>The red line under the user name box. Empty means it's fine.</summary>
        public string UserNameError
        {
            get => _userNameError;
            set => SetProperty(ref _userNameError, value);
        }

        // the password lives only in this property while the page is open.
        // it is never saved and never logged
        private string _password = string.Empty;
        /// <summary>What's typed in the password box. Wiped as soon as sign in finishes or gets cancelled.</summary>
        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                    PasswordError = string.Empty;
            }
        }

        private string _passwordError = string.Empty;
        /// <summary>The red line under the password box. Empty means it's fine.</summary>
        public string PasswordError
        {
            get => _passwordError;
            set => SetProperty(ref _passwordError, value);
        }

        // /* ---------- busy and error state ---------- */

        // true while the login request is on its way: shows the spinner
        // and turns the buttons off
        private bool _isBusy;
        /// <summary>True while the login request is on its way.</summary>
        public bool IsBusy
        {
            get => _isBusy;
            set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); }
        }

        /// <summary>The opposite of IsBusy, so the buttons can bind to it without a converter.</summary>
        public bool IsNotBusy => !IsBusy;

        // what went wrong, in plain words (wrong password, server not running...)
        private string _errorMessage = string.Empty;
        /// <summary>What went wrong, in plain words, shown in the error card.</summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set { SetProperty(ref _errorMessage, value); OnPropertyChanged(nameof(HasError)); }
        }

        /// <summary>True when there's an error to show, so the card only shows up when needed.</summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        // /* ---------- buttons ---------- */

        /// <summary>The Sign In button (and the error card's Try Again).</summary>
        public RelayCommand SignInCommand { get; }
        /// <summary>The Cancel button.</summary>
        public RelayCommand CancelCommand { get; }

        /// <summary>Checks both boxes, tries the login, then goes back and lets the waiting save or delete carry on.</summary>
        private async Task SignInAsync()
        {
            if (IsBusy)
                return;

            // flag every empty box at once so it's clear exactly what's missing
            UserNameError = string.IsNullOrWhiteSpace(UserName) ? "User name is required." : string.Empty;
            PasswordError = string.IsNullOrEmpty(Password) ? "Password is required." : string.Empty;

            if (UserNameError.Length > 0 || PasswordError.Length > 0)
            {
                ErrorMessage = string.Empty;
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                await _authService.SignInAsync(UserName.Trim(), Password);
            }
            catch (ApiRequestException exception)
            {
                // covers a wrong password (ApiValidationException) and a server
                // that can't be reached: both show their message here
                ErrorMessage = exception.Message;
                IsBusy = false;
                return;
            }

            Password = string.Empty;
            IsBusy = false;

            // close this page first, then let the waiting save or delete carry on,
            // so the two don't try to navigate at the same moment
            await _navigation.GoToAsync(Routes.Back);
            _authService.CompleteLogin(true);
        }

        /// <summary>Wipes the password, goes back, and tells the waiting save or delete the login didn't happen.</summary>
        private async Task CancelAsync()
        {
            Password = string.Empty;
            await _navigation.GoToAsync(Routes.Back);
            _authService.CompleteLogin(false);
        }
    }
}
