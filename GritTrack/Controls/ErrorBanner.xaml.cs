using System.Windows.Input;

namespace GritTrack.Controls
{
    /// <summary>
    /// The shared big error card. Title + Message always, plus an action button
    /// (like Try Again) only when the page gives it ActionText and ActionCommand.
    /// </summary>
    public partial class ErrorBanner : ContentView
    {
        // /* ---------- setup ---------- */

        /// <summary>Builds the card.</summary>
        public ErrorBanner()
        {
            InitializeComponent();
        }

        // /* ---------- title and message ---------- */

        /// <summary>The hookup that lets a page bind the bold headline.</summary>
        public static readonly BindableProperty TitleProperty =
            BindableProperty.Create(
                nameof(Title),
                typeof(string),
                typeof(ErrorBanner),
                string.Empty,
                propertyChanged: OnTitleChanged);

        /// <summary>The bold headline, like "Couldn't load your courses".</summary>
        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>Copies the new headline onto the label.</summary>
        private static void OnTitleChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ErrorBanner banner)
                banner.TitleLabel.Text = (string)newValue;
        }

        /// <summary>The hookup that lets a page bind the explanation line.</summary>
        public static readonly BindableProperty MessageProperty =
            BindableProperty.Create(
                nameof(Message),
                typeof(string),
                typeof(ErrorBanner),
                string.Empty,
                propertyChanged: OnMessageChanged);

        /// <summary>The plain words under the headline saying what went wrong.</summary>
        public string Message
        {
            get => (string)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        /// <summary>Copies the new message onto the label, and gives screen readers the headline and message together.</summary>
        private static void OnMessageChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ErrorBanner banner)
            {
                banner.MessageLabel.Text = (string)newValue;
                SemanticProperties.SetDescription(banner.MessageLabel, $"{banner.Title}. {newValue}");
            }
        }

        // /* ---------- the action button ---------- */

        /// <summary>The hookup that lets a page bind the button's words.</summary>
        public static readonly BindableProperty ActionTextProperty =
            BindableProperty.Create(
                nameof(ActionText),
                typeof(string),
                typeof(ErrorBanner),
                string.Empty,
                propertyChanged: OnActionChanged);

        /// <summary>The button's words, like "Try Again". Leave it empty and there's no button.</summary>
        public string ActionText
        {
            get => (string)GetValue(ActionTextProperty);
            set => SetValue(ActionTextProperty, value);
        }

        /// <summary>The hookup that lets a page bind what the button does.</summary>
        public static readonly BindableProperty ActionCommandProperty =
            BindableProperty.Create(
                nameof(ActionCommand),
                typeof(ICommand),
                typeof(ErrorBanner),
                null,
                propertyChanged: OnActionChanged);

        /// <summary>What the button does when tapped. No command means no button.</summary>
        public ICommand? ActionCommand
        {
            get => (ICommand?)GetValue(ActionCommandProperty);
            set => SetValue(ActionCommandProperty, value);
        }

        /// <summary>False while a retry is already running, so it can't get double tapped. This is the hookup for binding it.</summary>
        public static readonly BindableProperty IsActionEnabledProperty =
            BindableProperty.Create(
                nameof(IsActionEnabled),
                typeof(bool),
                typeof(ErrorBanner),
                true,
                propertyChanged: OnActionChanged);

        /// <summary>False while a retry is already running, so it can't get double tapped.</summary>
        public bool IsActionEnabled
        {
            get => (bool)GetValue(IsActionEnabledProperty);
            set => SetValue(IsActionEnabledProperty, value);
        }

        /// <summary>Text, command and enabled all land here, the button just follows them.</summary>
        private static void OnActionChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is not ErrorBanner banner)
                return;

            banner.ActionButton.Text = banner.ActionText;
            banner.ActionButton.Command = banner.ActionCommand;
            banner.ActionButton.IsEnabled = banner.IsActionEnabled;
            banner.ActionButton.IsVisible = !string.IsNullOrEmpty(banner.ActionText) && banner.ActionCommand is not null;
        }
    }
}
