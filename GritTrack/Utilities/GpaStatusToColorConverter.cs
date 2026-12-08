using GritTrack.Services;
using System.Globalization;

namespace GritTrack.Utilities
{
    /// <summary>
    /// The one required converter: takes a GpaStatus from the page model
    /// and turns it into a color the page can use for a status card.
    /// That way the page never needs to know what "Safe/Watch/AtRisk" means.
    /// </summary>
    public class GpaStatusToColorConverter : IValueConverter
    {
        /// <summary>Picks the card color for a GPA status. Anything that isn't a status gets gray.</summary>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not GpaStatus status)
                return Colors.Gray;

            return status switch
            {
                GpaStatus.Safe => Color.FromArgb("#9fe0bd"),   // Mint
                GpaStatus.Watch => Color.FromArgb("#f2e3a6"),  // Butter
                GpaStatus.AtRisk => Color.FromArgb("#f6adbf"), // Pink
                _ => Color.FromArgb("#232323")                 // ink-500 hairline
            };
        }

        /// <summary>Never used. The status gets worked out from the grades, the screen never sets it.</summary>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException("One-way converter: status is derived, never set from the UI.");
        }
    }
}
