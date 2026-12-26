// same idea as MauiStandIns.cs, for the two things the course list's page model uses
namespace Microsoft.Maui.Controls
{
    /// <summary>Same shape as MAUI's: a page model that takes data from the page before it.</summary>
    public interface IQueryAttributable
    {
        /// <summary>Gets handed whatever the last page passed over.</summary>
        void ApplyQueryAttributes(IDictionary<string, object> query);
    }
}

namespace Microsoft.Maui.ApplicationModel
{
    /// <summary>Stand in for MAUI's MainThread. There's only one thread that matters in a test, so it runs right away.</summary>
    public static class MainThread
    {
        /// <summary>Runs the action now.</summary>
        public static void BeginInvokeOnMainThread(Action action) => action();
    }
}
