using Microsoft.Extensions.DependencyInjection;

namespace GritTrack
{
    /// <summary>The app itself. Starts up and hands the window its shell (the menu and pages).</summary>
    public partial class App : Application
    {
        private readonly AppShell _shell;

        /// <summary>
        /// AppShell comes from dependency injection now because it needs its
        /// own PageModel (the one that supplies the flyout title).
        /// </summary>
        public App(AppShell shell)
        {
            InitializeComponent();
            _shell = shell;
        }

        /// <summary>Makes the main window and puts the shell in it.</summary>
        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(_shell);
        }
    }
}
