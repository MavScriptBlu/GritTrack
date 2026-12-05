using System.Windows.Input;

namespace GritTrack.Controls
{
    /// <summary>
    /// Label + text box + error line, all in one. The page hands it a LabelText,
    /// a Text to bind to and an ErrorText. Empty ErrorText = happy box,
    /// anything in it = pink outline and the message underneath.
    /// </summary>
    public partial class ValidatedField : ContentView
    {
        // /* ---------- colors and setup ---------- */

        private static readonly Color ErrorColor = Color.FromArgb("#f6adbf");
        private static readonly Color ErrorTint = Color.FromArgb("#1f1014");
        private static readonly Color RestingColor = Color.FromArgb("#333333");
        private static readonly Color FallbackFocusColor = Color.FromArgb("#9fe0bd");

        // true while the cursor is in this box, so it can get the accent outline
        private bool _isFocused;

        /// <summary>Builds the field.</summary>
        public ValidatedField()
        {
            InitializeComponent();
        }

        // /* ---------- label ---------- */

        /// <summary>The small label above the box. This is the hookup that lets a page bind it.</summary>
        public static readonly BindableProperty LabelTextProperty =
            BindableProperty.Create(
                nameof(LabelText),
                typeof(string),
                typeof(ValidatedField),
                string.Empty,
                propertyChanged: OnLabelTextChanged);

        /// <summary>The small label above the box.</summary>
        public string LabelText
        {
            get => (string)GetValue(LabelTextProperty);
            set => SetValue(LabelTextProperty, value);
        }

        /// <summary>Copies the new label on, then redoes the look so screen readers get the new name too.</summary>
        private static void OnLabelTextChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
            {
                field.FieldLabel.Text = (string)newValue;
                field.RefreshLook();
            }
        }

        // /* ---------- the typed text ---------- */

        /// <summary>What the user typed. Two way, so the PageModel property stays in sync.</summary>
        public static readonly BindableProperty TextProperty =
            BindableProperty.Create(
                nameof(Text),
                typeof(string),
                typeof(ValidatedField),
                string.Empty,
                BindingMode.TwoWay,
                propertyChanged: OnTextChanged);

        /// <summary>What the user typed.</summary>
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>The page changed the text, so push it into the box (skipped when it already matches, so typing doesn't loop).</summary>
        private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
            {
                string newText = (string?)newValue ?? string.Empty;
                if ((field.FieldEntry.Text ?? string.Empty) != newText)
                    field.FieldEntry.Text = newText;
            }
        }

        /// <summary>The user typed, so pass it up to Text and on to the page.</summary>
        private void OnEntryTextChanged(object? sender, TextChangedEventArgs eventArguments)
        {
            Text = eventArguments.NewTextValue ?? string.Empty;
        }

        /// <summary>The hookup that lets a page bind the gray hint text.</summary>
        public static readonly BindableProperty PlaceholderProperty =
            BindableProperty.Create(
                nameof(Placeholder),
                typeof(string),
                typeof(ValidatedField),
                string.Empty,
                propertyChanged: OnPlaceholderChanged);

        /// <summary>Gray hint text that shows while the box is empty.</summary>
        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        /// <summary>Copies the new hint into the box.</summary>
        private static void OnPlaceholderChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.FieldEntry.Placeholder = (string)newValue;
        }

        // /* ---------- error message ---------- */

        /// <summary>What's wrong with this box. Empty means nothing is wrong. This is the hookup for binding it.</summary>
        public static readonly BindableProperty ErrorTextProperty =
            BindableProperty.Create(
                nameof(ErrorText),
                typeof(string),
                typeof(ValidatedField),
                string.Empty,
                propertyChanged: OnErrorTextChanged);

        /// <summary>What's wrong with this box. Empty means nothing is wrong.</summary>
        public string ErrorText
        {
            get => (string)GetValue(ErrorTextProperty);
            set => SetValue(ErrorTextProperty, value);
        }

        /// <summary>The error changed, so redo the outline and the message line.</summary>
        private static void OnErrorTextChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.RefreshLook();
        }

        // /* ---------- keyboard settings ---------- */

        /// <summary>The hookup that lets a page pick which keyboard pops up.</summary>
        public static readonly BindableProperty KeyboardProperty =
            BindableProperty.Create(
                nameof(Keyboard),
                typeof(Keyboard),
                typeof(ValidatedField),
                Keyboard.Default,
                propertyChanged: OnKeyboardChanged);

        /// <summary>Which keyboard pops up (numbers, email, regular...).</summary>
        public Keyboard Keyboard
        {
            get => (Keyboard)GetValue(KeyboardProperty);
            set => SetValue(KeyboardProperty, value);
        }

        /// <summary>Hands the keyboard choice to the box, falling back to the regular one.</summary>
        private static void OnKeyboardChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.FieldEntry.Keyboard = (Keyboard?)newValue ?? Keyboard.Default;
        }

        /// <summary>The hookup that lets a page turn on password dots.</summary>
        public static readonly BindableProperty IsPasswordProperty =
            BindableProperty.Create(
                nameof(IsPassword),
                typeof(bool),
                typeof(ValidatedField),
                false,
                propertyChanged: OnIsPasswordChanged);

        /// <summary>True hides what's typed behind dots.</summary>
        public bool IsPassword
        {
            get => (bool)GetValue(IsPasswordProperty);
            set => SetValue(IsPasswordProperty, value);
        }

        /// <summary>Turns the dots on or off in the box.</summary>
        private static void OnIsPasswordChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.FieldEntry.IsPassword = (bool)newValue;
        }

        /// <summary>The hookup that lets a page pick what the keyboard's Enter key says.</summary>
        public static readonly BindableProperty ReturnTypeProperty =
            BindableProperty.Create(
                nameof(ReturnType),
                typeof(ReturnType),
                typeof(ValidatedField),
                ReturnType.Default,
                propertyChanged: OnReturnTypeChanged);

        /// <summary>What the keyboard's Enter key says (Next, Done, Go...).</summary>
        public ReturnType ReturnType
        {
            get => (ReturnType)GetValue(ReturnTypeProperty);
            set => SetValue(ReturnTypeProperty, value);
        }

        /// <summary>Hands the Enter key choice to the box.</summary>
        private static void OnReturnTypeChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.FieldEntry.ReturnType = (ReturnType)newValue;
        }

        /// <summary>Runs when the user hits Enter / Done on the keyboard. This is the hookup for binding it.</summary>
        public static readonly BindableProperty ReturnCommandProperty =
            BindableProperty.Create(
                nameof(ReturnCommand),
                typeof(ICommand),
                typeof(ValidatedField),
                null,
                propertyChanged: OnReturnCommandChanged);

        /// <summary>Runs when the user hits Enter / Done on the keyboard.</summary>
        public ICommand? ReturnCommand
        {
            get => (ICommand?)GetValue(ReturnCommandProperty);
            set => SetValue(ReturnCommandProperty, value);
        }

        /// <summary>Hands the Enter key command to the box.</summary>
        private static void OnReturnCommandChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ValidatedField field)
                field.FieldEntry.ReturnCommand = newValue as ICommand;
        }

        // /* ---------- how the box looks ---------- */

        /// <summary>Cursor moved into the box, so light up the outline.</summary>
        private void OnEntryFocused(object? sender, FocusEventArgs eventArguments)
        {
            _isFocused = true;
            RefreshLook();
        }

        /// <summary>Cursor left the box, so it goes back to quiet.</summary>
        private void OnEntryUnfocused(object? sender, FocusEventArgs eventArguments)
        {
            _isFocused = false;
            RefreshLook();
        }

        /// <summary>
        /// One place that decides how the box looks:
        /// error = thick pink + tint, focused = thick accent, otherwise quiet gray.
        /// </summary>
        private void RefreshLook()
        {
            bool hasError = !string.IsNullOrEmpty(ErrorText);

            ErrorLabel.Text = ErrorText ?? string.Empty;
            ErrorLabel.IsVisible = hasError;

            if (hasError)
            {
                FieldBorder.Stroke = new SolidColorBrush(ErrorColor);
                FieldBorder.StrokeThickness = 2;
                FieldBorder.BackgroundColor = ErrorTint;
            }
            else if (_isFocused)
            {
                FieldBorder.Stroke = new SolidColorBrush(GetFocusColor());
                FieldBorder.StrokeThickness = 2;
                FieldBorder.BackgroundColor = Colors.Transparent;
            }
            else
            {
                FieldBorder.Stroke = new SolidColorBrush(RestingColor);
                FieldBorder.StrokeThickness = 1;
                FieldBorder.BackgroundColor = Colors.Transparent;
            }

            // screen readers get the problem along with the field name
            SemanticProperties.SetDescription(
                FieldEntry,
                hasError ? $"{LabelText}. {ErrorText}" : LabelText);
        }

        /// <summary>
        /// AccentColor is rewritten by ThemeService as the GPA status changes,
        /// so read it fresh each time instead of saving a copy.
        /// </summary>
        private static Color GetFocusColor()
        {
            if (Application.Current?.Resources.TryGetValue("AccentColor", out object? accent) == true && accent is Color accentColor)
                return accentColor;

            return FallbackFocusColor;
        }
    }
}
