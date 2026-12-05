using Foundation;

namespace GritTrack
{
    /// <summary>iPhone and iPad startup boilerplate. It just hands off to MauiProgram so this runs the same app as everyone else.</summary>
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        /// <summary>Builds the shared app from MauiProgram.</summary>
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
