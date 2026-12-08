using System.Windows.Input;

namespace GritTrack.PageModels
{
    /// <summary>
    /// Hand-built button command, no CommunityToolkit [RelayCommand]
    /// shortcut. This is what the "Commands and Converters" lesson
    /// describes: Execute runs the action, CanExecute controls whether
    /// the bound button is enabled.
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        /// <summary>Takes what to do on tap, and an optional check for whether the button should be enabled.</summary>
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>Fires when the button should check again if it's enabled.</summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>True when the button can be tapped. No check given means always yes.</summary>
        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        /// <summary>Runs the action.</summary>
        public void Execute(object? parameter) => _execute();

        /// <summary>Call when something changed that might turn the button on or off.</summary>
        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Generic version for commands that need a parameter
    /// (like "which course did you tap").
    /// </summary>
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Func<T?, bool>? _canExecute;

        /// <summary>Takes what to do with the tapped thing, and an optional enabled check.</summary>
        public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>Fires when the button should check again if it's enabled.</summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>True when the button can be tapped. No check given means always yes.</summary>
        public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;

        /// <summary>Runs the action with whatever got passed in.</summary>
        public void Execute(object? parameter) => _execute((T?)parameter);

        /// <summary>Call when something changed that might turn the button on or off.</summary>
        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
