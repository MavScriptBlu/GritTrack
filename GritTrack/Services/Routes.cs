namespace GritTrack.Services
{
    /// <summary>
    /// Every Shell route lives here so the names are only typed once.
    /// AppShell registers the pushed pages from this list.
    /// </summary>
    public static class Routes
    {
        /// <summary>The list is a ShellContent in AppShell.xaml (the home screen).</summary>
        public const string CourseList = "CourseListPage";

        // pushed on top of the list, registered in AppShell.xaml.cs

        /// <summary>One course's details page.</summary>
        public const string CourseDetail = "CourseDetailPage";

        /// <summary>The add (or edit) course form.</summary>
        public const string AddCourse = "AddCoursePage";

        /// <summary>The sign in page.</summary>
        public const string Login = "LoginPage";

        /// <summary>The make a new account page. Opens on top of the sign in page.</summary>
        public const string CreateAccount = "CreateAccountPage";

        // relative routes: go back one page, or two

        /// <summary>Go back one page.</summary>
        public const string Back = "..";

        /// <summary>Go back two pages.</summary>
        public const string BackTwice = "../..";
    }

    /// <summary>The labels used when handing an object from one page to the next.</summary>
    public static class QueryKeys
    {
        /// <summary>The course a page should show.</summary>
        public const string Course = "Course";

        /// <summary>The course the add page should open up for editing.</summary>
        public const string EditCourse = "EditCourse";

        /// <summary>A course that just got saved, handed back so the page can update.</summary>
        public const string SavedCourse = "SavedCourse";

        /// <summary>A course that just got deleted, handed back so the page can drop it.</summary>
        public const string DeletedCourse = "DeletedCourse";
    }
}
