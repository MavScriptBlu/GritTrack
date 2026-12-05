using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// CourseDetailPageModel gets the "Course" from Shell and handles
    /// back, edit and delete itself. The page just tells it when it's on screen.
    /// </summary>
    public partial class CourseDetailPage : ContentPage
    {
        private readonly CourseDetailPageModel _viewModel;

        /// <summary>Builds the page and plugs in its page model.</summary>
        public CourseDetailPage(CourseDetailPageModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
        }

        /// <summary>Page is showing, so start listening for sign in changes.</summary>
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _viewModel.Activate();
        }

        /// <summary>Page is gone, so stop listening and let it get cleaned up.</summary>
        protected override void OnDisappearing()
        {
            _viewModel.Deactivate();
            base.OnDisappearing();
        }
    }
}
