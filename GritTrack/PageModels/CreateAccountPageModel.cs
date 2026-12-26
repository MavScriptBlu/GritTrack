using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The create account screen. Sits on top of the sign in page. When it works they're
    /// signed in already, so it closes both pages and lets a waiting save carry on.
    /// </summary>
    public class CreateAccountPageModel : BaseViewModel
    {
        // /* ---------- services and setup ---------- */

        private readonly IAuthService _authService;
        private readonly INavigationService _navigation;

        /// <summary>Takes the login and navigation services and wires up the two buttons.</summary>
        public CreateAccountPageModel(IAuthService authService, INavigationService navigation)
        {
            _authService = authService;
            _navigation = navigation;

            CreateAccountCommand = new RelayCommand(() => _ = CreateAccountAsync());
            BackToSignInCommand = new RelayCommand(() => _ = BackToSignInAsync());
        }

        // /* ---------- the three boxes ---------- */

        // typing in a box wipes that box's error, same as the other forms
        private string _email = string.Empty;
        /// <summary>What's typed in the email box.</summary>
        public string Email
        {
            get => _email;
            set
            {
                if (SetProperty(ref _email, value))
                    EmailError = string.Empty;
            }
        }

        private string _emailError = string.Empty;
        /// <summary>The line under the email box. Empty means it's fine.</summary>
        public string EmailError
        {
            get => _emailError;
            set => SetProperty(ref _emailError, value);
        }

        // both passwords live only in these properties while the page is open.
        // they are never saved and never logged
        private string _password = string.Empty;
        /// <summary>The password they want.</summary>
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
        /// <summary>The line under the password box. Empty means it's fine.</summary>
        public string PasswordError
        {
            get => _passwordError;
            set => SetProperty(ref _passwordError, value);
        }

        private string _passwordAgain = string.Empty;
        /// <summary>The same password again. There's no reset yet, so a typo here would lock them out for good.</summary>
        public string PasswordAgain
        {
            get => _passwordAgain;
            set
            {
                if (SetProperty(ref _passwordAgain, value))
                    PasswordAgainError = string.Empty;
            }
        }

        private string _passwordAgainError = string.Empty;
        /// <summary>The line under the second password box. Empty means it's fine.</summary>
        public string PasswordAgainError
        {
            get => _passwordAgainError;
            set => SetProperty(ref _passwordAgainError, value);
        }

        // /* ---------- busy and error state ---------- */

        private bool _isBusy;
        /// <summary>True while the request is on its way. Shows the spinner and turns the buttons off.</summary>
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                SetProperty(ref _isBusy, value);
                OnPropertyChanged(nameof(IsNotBusy));
            }
        }

        /// <summary>The opposite of IsBusy, so the buttons can bind to it without a converter.</summary>
        public bool IsNotBusy => !IsBusy;

        private string _errorMessage = string.Empty;
        /// <summary>What the server said went wrong (email taken, not running...), in plain words.</summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                SetProperty(ref _errorMessage, value);
                OnPropertyChanged(nameof(HasError));
            }
        }

        /// <summary>True when there's an error to show, so the card only shows up when needed.</summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        // /* ---------- buttons ---------- */

        /// <summary>The Create Account button (and the error card's Try Again).</summary>
        public RelayCommand CreateAccountCommand { get; }
        /// <summary>The back arrow and the "I already have an account" button.</summary>
        public RelayCommand BackToSignInCommand { get; }

        /// <summary>Checks all three boxes, makes the account, then closes this page and the sign in page under it.</summary>
        private async Task CreateAccountAsync()
        {
            if (IsBusy)
                return;

            // light up every bad box at once
            EmailError = AccountRules.CheckEmail(Email);
            PasswordError = AccountRules.CheckNewPassword(Password);
            PasswordAgainError = AccountRules.CheckPasswordsMatch(Password, PasswordAgain);

            ErrorMessage = string.Empty;
            if (EmailError.Length > 0 || PasswordError.Length > 0 || PasswordAgainError.Length > 0)
                return;

            IsBusy = true;

            try
            {
                await _authService.RegisterAsync(Email, Password);
            }
            catch (ApiRequestException exception)
            {
                ErrorMessage = exception.Message;
                IsBusy = false;
                return;
            }

            ForgetPasswords();
            IsBusy = false;

            // close both pages first, then let the waiting save carry on (same order as LoginPageModel)
            await _navigation.GoToAsync(Routes.BackTwice);
            _authService.CompleteLogin(true);
        }

        /// <summary>Back to the sign in page. Whatever was waiting on a login is still waiting there.</summary>
        private async Task BackToSignInAsync()
        {
            if (IsBusy)
                return;

            ForgetPasswords();
            await _navigation.GoToAsync(Routes.Back);
        }

        /// <summary>Wipes both password boxes.</summary>
        private void ForgetPasswords()
        {
            Password = string.Empty;
            PasswordAgain = string.Empty;
        }
    }
}
