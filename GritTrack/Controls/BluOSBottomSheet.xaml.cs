using System.Windows.Input;

namespace GritTrack.Controls
{
    /// <summary>One shared popup card, used everywhere instead of copy-pasting it.</summary>
    public partial class BluOSBottomSheet : ContentView
    {
        // /* ---------- setup ---------- */

        /// <summary>Builds the card, starting closed.</summary>
        public BluOSBottomSheet()
        {
            InitializeComponent();

            // closed by default, so let clicks fall through to the page underneath
            InputTransparent = true;
        }

        // /* ---------- open and closed ---------- */

        /// <summary>True = card is showing. This is the hookup that lets a page bind to IsOpen.</summary>
        public static readonly BindableProperty IsOpenProperty =
            BindableProperty.Create(
                nameof(IsOpen),
                typeof(bool),
                typeof(BluOSBottomSheet),
                false,
                propertyChanged: OnIsOpenChanged);

        /// <summary>True = card is showing.</summary>
        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        /// <summary>Shows or hides the card, and only lets it catch taps while it's open.</summary>
        private static void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is BluOSBottomSheet sheet)
            {
                bool open = (bool)newValue;
                sheet.RootGrid.IsVisible = open;

                // this control sits over the WHOLE page. on Windows an invisible
                // full-page layer still eats clicks and typing, so the boxes,
                // taps and Open cards underneath went dead. only catch
                // input while the card is actually open.
                sheet.InputTransparent = !open;
            }
        }

        // /* ---------- title ---------- */

        /// <summary>Big text at the top of the card. This is the hookup that lets a page bind to SheetTitle.</summary>
        public static readonly BindableProperty SheetTitleProperty =
            BindableProperty.Create(
                nameof(SheetTitle),
                typeof(string),
                typeof(BluOSBottomSheet),
                string.Empty,
                propertyChanged: OnSheetTitleChanged);

        /// <summary>Big text at the top of the card.</summary>
        public string SheetTitle
        {
            get => (string)GetValue(SheetTitleProperty);
            set => SetValue(SheetTitleProperty, value);
        }

        /// <summary>Copies the new title onto the label.</summary>
        private static void OnSheetTitleChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is BluOSBottomSheet sheet)
                sheet.TitleLabel.Text = (string)newValue;
        }

        // /* ---------- what goes inside ---------- */

        /// <summary>Whatever the calling page wants shown inside the card. This is the hookup for binding it.</summary>
        public static readonly BindableProperty SheetContentProperty =
            BindableProperty.Create(
                nameof(SheetContent),
                typeof(View),
                typeof(BluOSBottomSheet),
                null,
                propertyChanged: OnSheetContentChanged);

        /// <summary>Whatever the calling page wants shown inside the card.</summary>
        public View SheetContent
        {
            get => (View)GetValue(SheetContentProperty);
            set => SetValue(SheetContentProperty, value);
        }

        /// <summary>Drops the new content into the card's middle.</summary>
        private static void OnSheetContentChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is BluOSBottomSheet sheet)
                sheet.ContentHost.Content = (View)newValue;
        }

        // /* ---------- closing ---------- */

        /// <summary>Runs when the dimmed backdrop is tapped, same as tapping Cancel. This is the hookup for binding it.</summary>
        public static readonly BindableProperty CloseCommandProperty =
            BindableProperty.Create(
                nameof(CloseCommand),
                typeof(ICommand),
                typeof(BluOSBottomSheet));

        /// <summary>Runs when the dimmed backdrop is tapped, same as tapping Cancel.</summary>
        public ICommand CloseCommand
        {
            get => (ICommand)GetValue(CloseCommandProperty);
            set => SetValue(CloseCommandProperty, value);
        }

        /// <summary>Tapping outside the card closes it, if the page says closing is OK right now.</summary>
        private void OnBackdropTapped(object? sender, TappedEventArgs eventArguments)
        {
            if (CloseCommand?.CanExecute(null) == true)
                CloseCommand.Execute(null);
        }
    }
}
