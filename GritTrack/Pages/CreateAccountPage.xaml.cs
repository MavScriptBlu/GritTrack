using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// The create account screen. Everything it does lives in CreateAccountPageModel,
    /// this page only wires the PageModel in.
    /// </summary>
    public partial class CreateAccountPage : ContentPage
    {
        /// <summary>Builds the page and plugs in its page model.</summary>
        public CreateAccountPage(CreateAccountPageModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
