using System.Globalization;

namespace GritTrack.Utilities
{
    /// <summary>
    /// Flips true to false and false to true. Used so the "Set starting
    /// GPA" link only shows when the entry boxes are CLOSED, using the
    /// same IsEditingStartingGpa flag the boxes use to show themselves.
    /// No need for two separate on/off switches doing the same job.
    /// </summary>
    public class InvertedBoolConverter : IValueConverter
    {
        /// <summary>Hands back the opposite of the true/false it gets.</summary>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }

        /// <summary>Same flip going the other way, so it works both directions.</summary>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }
    }
}
