using GritTrack.PageModels;

namespace GritTrack.Pages
{
    // CourseDetailPageModel receives the "Course" from Shell and handles
    // back, edit and delete itself. the page just tells it when it's on screen
    public partial class CourseDetailPage : ContentPage
    {
        private readonly CourseDetailPageModel _viewModel;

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
