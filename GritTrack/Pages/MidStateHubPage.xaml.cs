using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// The Mid-State Hub tab. All the real work is in MidStateHubPageModel,
    /// this just hooks it up and refreshes the course picker each time the tab shows.
    /// </summary>
    public partial class MidStateHubPage : ContentPage
    {
        private readonly MidStateHubPageModel _viewModel;

        /// <summary>Builds the page and plugs in its page model.</summary>
        public MidStateHubPage(MidStateHubPageModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        /// <summary>Tab is showing, so reload the course picker in case a class was added since last time.</summary>
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _ = _viewModel.LoadCoursesAsync();
        }
    }
}
