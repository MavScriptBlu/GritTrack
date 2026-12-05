using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// The home screen. All the loading, navigating, saving and deleting lives in
    /// CourseListPageModel, this page only wires the PageModel in.
    /// </summary>
    public partial class CourseListPage : ContentPage
    {
        /// <summary>Builds the page and plugs in its page model.</summary>
        public CourseListPage(CourseListPageModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
