namespace GritTrack.Services
{
    /// <summary>Changes the app's look on the fly. Lets PageModels recolor things without touching Application.Current.</summary>
    public interface IThemeService
    {
        /// <summary>Rewrites the app-wide accent color to match the given GPA status.</summary>
        void ApplyGpaStatusTheme(GpaStatus status);
    }
}
