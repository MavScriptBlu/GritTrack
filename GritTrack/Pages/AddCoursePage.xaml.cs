using GritTrack.PageModels;

namespace GritTrack.Pages
{
    /// <summary>
    /// Add and Edit share this page. AddCoursePageModel gets "EditCourse" from Shell
    /// on its own, saves, and goes back itself, so there's nothing left to do here but wire it in.
    /// </summary>
    public partial class AddCoursePage : ContentPage
    {
        /// <summary>Builds the page and plugs in its page model.</summary>
        public AddCoursePage(AddCoursePageModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
