using Android.App;
using Android.Runtime;

namespace GritTrack
{
    /// <summary>Android startup boilerplate. It just hands off to MauiProgram so Android runs the same app as everyone else.</summary>
    [Application]
    public class MainApplication : MauiApplication
    {
        /// <summary>Android calls this when it starts the app. Nothing extra to do here.</summary>
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        /// <summary>Builds the shared app from MauiProgram.</summary>
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
