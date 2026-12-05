using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GritTrack.PageModels
{
    /// <summary>
    /// Hand-built base class for every page model, no code-writing shortcuts.
    /// Every PageModel inherits this so the page can bind to properties
    /// and get told when they change.
    /// </summary>
    public class BaseViewModel : INotifyPropertyChanged
    {
        /// <summary>Fires whenever a property changes, so the screen knows to redraw it.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Sets the backing field and raises PropertyChanged ONLY if the
        /// value actually changed. This is the pattern from the "What is
        /// SetProperty" lesson: ref lets us write straight into the
        /// caller's backing field instead of handing back a copy.
        /// </summary>
        protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value))
                return false;

            backingStore = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <summary>Tells the screen one property changed. Leave the name off and it uses whoever called it.</summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
