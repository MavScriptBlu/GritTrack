using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace GritTrack.WinUI
{
    /// <summary>Windows startup boilerplate. It just hands off to MauiProgram so Windows runs the same app as everyone else.</summary>
    public partial class App : MauiWinUIApplication
    {
        /// <summary>
        /// Sets up the one app object. This is the very first of our code that runs on Windows,
        /// so it's the Windows version of a Main method.
        /// </summary>
        public App()
        {
            this.InitializeComponent();
        }

        /// <summary>Builds the shared app from MauiProgram.</summary>
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }

}
