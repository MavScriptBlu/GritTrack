using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// The sign in screen. All the signing in and navigating lives in LoginPageModel,
    /// this page only wires the PageModel in.
    /// </summary>
    public partial class LoginPage : ContentPage
    {
        /// <summary>Builds the page and plugs in its page model.</summary>
        public LoginPage(LoginPageModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
