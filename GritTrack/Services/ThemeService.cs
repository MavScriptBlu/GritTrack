namespace GritTrack.Services
{
    /// <summary>
    /// The dynamic resource in the app: rewrites the accent color while it runs, and every {DynamicResource AccentColor}
    /// spot repaints right away. called from CourseListPageModel every time GPA recalculates, so the whole app's color matches where the GPA sits.
    /// </summary>
    public class ThemeService : IThemeService
    {
        /// <summary>Picks mint, butter or pink for the status and drops it into the app's AccentColor.</summary>
        public void ApplyGpaStatusTheme(GpaStatus status)
        {
            if (Application.Current is null)
                return;

            Color accent = status switch
            {
                GpaStatus.Safe => Color.FromArgb("#9fe0bd"),   // Mint
                GpaStatus.Watch => Color.FromArgb("#f2e3a6"),  // Butter
                GpaStatus.AtRisk => Color.FromArgb("#f6adbf"), // Pink
                _ => Color.FromArgb("#20B2AA")                 // lightseagreen default
            };

            // setting this key directly is what makes DynamicResource
            // bindings react everywhere in the app
            Application.Current.Resources["AccentColor"] = accent;
        }
    }
}
