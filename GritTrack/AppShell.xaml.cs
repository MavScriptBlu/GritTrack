using GritTrack.PageModels;
using GritTrack.Services;

namespace GritTrack
{
    /// <summary>The frame around every page: the flyout menu, the tabs, and the routes for moving between pages.</summary>
    public partial class AppShell : Shell
    {
        /// <summary>Hooks up the shell's page model and registers every page the app can jump to.</summary>
        public AppShell(AppShellViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;

            // every page that gets pushed on top of the list needs a route.
            // names come from Routes so they're only typed in one place.
            // CourseListPage is already set up in AppShell.xaml, so Shell
            // already knows that one
            Routing.RegisterRoute(Routes.CourseDetail, typeof(Pages.CourseDetailPage));
            Routing.RegisterRoute(Routes.AddCourse, typeof(Pages.AddCoursePage));
            Routing.RegisterRoute(Routes.Login, typeof(Pages.LoginPage));
            Routing.RegisterRoute(Routes.CreateAccount, typeof(Pages.CreateAccountPage));
        }
    }
}
