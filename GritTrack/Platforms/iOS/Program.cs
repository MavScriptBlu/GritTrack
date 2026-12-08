using ObjCRuntime;
using UIKit;

namespace GritTrack
{
    /// <summary>Apple startup boilerplate: where the app first starts running.</summary>
    public class Program
    {
        /// <summary>This is the main entry point of the application.</summary>
        static void Main(string[] args)
        {
            // a different Application Delegate class (other than "AppDelegate") would go here
            UIApplication.Main(args, null, typeof(AppDelegate));
        }
    }
}
