using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The add / edit course form. Checks every box before saving, shows plain-word
    /// errors, and sends you back to the list with the saved course when it works.
    /// </summary>
    public class AddCoursePageModel : BaseViewModel, IQueryAttributable
    {
        // /* ---------- services and setup ---------- */

        private readonly ICourseRepository _courseRepository;
        private readonly IAuthService _authService;
        private readonly INavigationService _navigation;

        // the course being edited, or null when this is a brand new one
        private int? _editingCourseId;

        /// <summary>Takes the services, fills the letter grade list, and wires up the buttons.</summary>
        public AddCoursePageModel(ICourseRepository courseRepository, IAuthService authService, INavigationService navigation)
        {
            _courseRepository = courseRepository;
            _authService = authService;
            _navigation = navigation;

            LetterGrades = new List<string> { "A", "A-", "B+", "B", "B-", "C+", "C", "C-", "D+", "D", "D-", "F" };
            LetterGrade = LetterGrades[0];

            SaveCommand = new RelayCommand(() => _ = SaveAsync());
            CancelCommand = new RelayCommand(() => _ = _navigation.GoToAsync(Routes.Back));
            ToggleGradePickerCommand = new RelayCommand(() => IsGradePickerOpen = !IsGradePickerOpen);
            SelectGradeCommand = new RelayCommand<string>(grade =>
            {
                if (!string.IsNullOrEmpty(grade))
                    LetterGrade = grade;
                IsGradePickerOpen = false;
            });
        }

        // /* ---------- page title and grade picker ---------- */

        /// <summary>Every letter grade you can pick, best to worst.</summary>
        public List<string> LetterGrades { get; }

        private bool _isGradePickerOpen;
        /// <summary>True while the grade picker card is open.</summary>
        public bool IsGradePickerOpen
        {
            get => _isGradePickerOpen;
            set => SetProperty(ref _isGradePickerOpen, value);
        }

        /// <summary>True when editing a course that already exists instead of adding a new one.</summary>
        public bool IsEditing => _editingCourseId.HasValue;

        private string _title = "Add Course";
        /// <summary>The page heading: "Add Course" or "Edit Course".</summary>
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string _saveButtonText = "Save Course";
        /// <summary>The save button's words: "Save Course" or "Save Changes".</summary>
        public string SaveButtonText
        {
            get => _saveButtonText;
            set => SetProperty(ref _saveButtonText, value);
        }

        // /* ---------- the form boxes ---------- */

        // typing in a box with an error wipes that box's error, so the pink
        // goes away the moment you start fixing it
        private string _name = string.Empty;
        /// <summary>The course name box.</summary>
        public string Name
        {
            get => _name;
            set
            {
                if (SetProperty(ref _name, value))
                    NameError = string.Empty;
            }
        }

        private string _courseCode = string.Empty;
        /// <summary>The course code box, like "CS-160".</summary>
        public string CourseCode
        {
            get => _courseCode;
            set
            {
                if (SetProperty(ref _courseCode, value))
                    CourseCodeError = string.Empty;
            }
        }

        private string _instructor = string.Empty;
        /// <summary>The instructor box. Allowed to be empty.</summary>
        public string Instructor
        {
            get => _instructor;
            set
            {
                if (SetProperty(ref _instructor, value))
                    InstructorError = string.Empty;
            }
        }

        // kept as text so a half typed number doesn't blow up, it gets checked on save
        private string _credits = "3";
        /// <summary>The credits box. Starts at 3 since most classes are 3 credits.</summary>
        public string Credits
        {
            get => _credits;
            set
            {
                if (SetProperty(ref _credits, value))
                    CreditsError = string.Empty;
            }
        }

        // /* ---------- error lines ---------- */

        // one error line per box. empty = box is fine
        private string _nameError = string.Empty;
        /// <summary>What's wrong with the name box. Empty means it's fine.</summary>
        public string NameError
        {
            get => _nameError;
            set => SetProperty(ref _nameError, value);
        }

        private string _courseCodeError = string.Empty;
        /// <summary>What's wrong with the course code box. Empty means it's fine.</summary>
        public string CourseCodeError
        {
            get => _courseCodeError;
            set => SetProperty(ref _courseCodeError, value);
        }

        private string _instructorError = string.Empty;
        /// <summary>What's wrong with the instructor box. Empty means it's fine.</summary>
        public string InstructorError
        {
            get => _instructorError;
            set => SetProperty(ref _instructorError, value);
        }

        private string _creditsError = string.Empty;
        /// <summary>What's wrong with the credits box. Empty means it's fine.</summary>
        public string CreditsError
        {
            get => _creditsError;
            set => SetProperty(ref _creditsError, value);
        }

        private string _letterGrade = string.Empty;
        /// <summary>The letter grade picked in the grade picker.</summary>
        public string LetterGrade
        {
            get => _letterGrade;
            set => SetProperty(ref _letterGrade, value);
        }

        // /* ---------- the error card and saving state ---------- */

        // big headline on the error card above Save
        private string _validationTitle = string.Empty;
        /// <summary>Big headline on the error card above Save.</summary>
        public string ValidationTitle
        {
            get => _validationTitle;
            set => SetProperty(ref _validationTitle, value);
        }

        private string _validationMessage = string.Empty;
        /// <summary>Every problem, one per line, under the headline.</summary>
        public string ValidationMessage
        {
            get => _validationMessage;
            set { SetProperty(ref _validationMessage, value); OnPropertyChanged(nameof(HasValidationMessage)); }
        }

        /// <summary>True when there's something to show, so the card stays hidden otherwise.</summary>
        public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

        private bool _isSaving;
        /// <summary>True while the save is on its way, so Save can't get double tapped.</summary>
        public bool IsSaving
        {
            get => _isSaving;
            set { SetProperty(ref _isSaving, value); OnPropertyChanged(nameof(IsNotSaving)); }
        }

        /// <summary>The opposite of IsSaving, for the buttons to bind to.</summary>
        public bool IsNotSaving => !IsSaving;

        private bool _canTryAgain;
        /// <summary>True when the last save failed in a way worth trying again (like the server being down).</summary>
        public bool CanTryAgain
        {
            get => _canTryAgain;
            set
            {
                if (SetProperty(ref _canTryAgain, value))
                    OnPropertyChanged(nameof(TryAgainText));
            }
        }

        /// <summary>
        /// The banner only grows a button when there's something worth retrying
        /// (server unreachable). Bad input gets no button, you just fix the box.
        /// </summary>
        public string TryAgainText => CanTryAgain ? "Try Again" : string.Empty;

        // /* ---------- buttons ---------- */

        /// <summary>The Save button (and the error card's Try Again).</summary>
        public RelayCommand SaveCommand { get; }
        /// <summary>The Cancel button. Goes back without saving.</summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>Opens or closes the grade picker.</summary>
        public RelayCommand ToggleGradePickerCommand { get; }
        /// <summary>Picks a letter grade and closes the picker.</summary>
        public RelayCommand<string> SelectGradeCommand { get; }

        // /* ---------- loading a course to edit ---------- */

        /// <summary>Shell calls this when the page opens. If it was handed a course, we're editing it.</summary>
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue(QueryKeys.EditCourse, out object? value) && value is Course course)
                Load(course);
        }

        /// <summary>Fills every box from an existing course and switches the page into edit mode.</summary>
        public void Load(Course course)
        {
            _editingCourseId = course.ID;
            Name = course.Name;
            CourseCode = course.CourseCode;
            Instructor = course.Instructor ?? string.Empty;
            Credits = course.Credits.ToString();
            LetterGrade = string.IsNullOrWhiteSpace(course.CurrentGrade) ? LetterGrades[0] : course.CurrentGrade;
            Title = "Edit Course";
            SaveButtonText = "Save Changes";
            OnPropertyChanged(nameof(IsEditing));
        }

        // /* ---------- checking and saving ---------- */

        /// <summary>
        /// Checks every box (not just the first bad one) so all the pink shows up at once.
        /// Same rules the API checks, so most bad saves never leave the phone.
        /// </summary>
        private bool Validate(out double credits)
        {
            credits = 0;

            NameError = string.Empty;
            CourseCodeError = string.Empty;
            InstructorError = string.Empty;
            CreditsError = string.Empty;

            if (string.IsNullOrWhiteSpace(Name))
                NameError = "Course name is required.";
            else if (Name.Trim().Length > 100)
                NameError = "Course name can't be longer than 100 characters.";

            if (string.IsNullOrWhiteSpace(CourseCode))
                CourseCodeError = "Course code is required.";
            else if (CourseCode.Trim().Length > 10)
                CourseCodeError = "Course code can't be longer than 10 characters.";

            if (!string.IsNullOrWhiteSpace(Instructor) && Instructor.Trim().Length > 100)
                InstructorError = "Instructor name can't be longer than 100 characters.";

            if (!string.IsNullOrWhiteSpace(Credits) && (!double.TryParse(Credits, out credits) || credits < 0 || credits > 6))
            {
                credits = 0;
                CreditsError = "Credits has to be a number from 0 to 6.";
            }

            List<string> problems = new[] { NameError, CourseCodeError, InstructorError, CreditsError }
                .Where(problem => !string.IsNullOrEmpty(problem))
                .ToList();

            if (problems.Count == 0)
            {
                ValidationTitle = string.Empty;
                ValidationMessage = string.Empty;
                return true;
            }

            ValidationTitle = problems.Count == 1 ? "One thing to fix" : $"{problems.Count} things to fix";
            ValidationMessage = string.Join(Environment.NewLine, problems);
            return false;
        }

        /// <summary>Checks the form, saves the course (asking for a login if needed), and goes back with it.</summary>
        private async Task SaveAsync()
        {
            if (IsSaving || !Validate(out double credits))
                return;

            Course course = new Course
            {
                ID = _editingCourseId ?? 0,
                Name = Name.Trim(),
                CourseCode = (CourseCode ?? string.Empty).Trim(),
                Instructor = (Instructor ?? string.Empty).Trim(),
                Credits = credits,
                CurrentGrade = LetterGrade
            };

            IsSaving = true;
            CanTryAgain = false;
            ValidationTitle = string.Empty;
            ValidationMessage = string.Empty;

            try
            {
                Course saved = await _authService.RunWriteAsync(() => _courseRepository.SaveCourseAsync(course));

                // editing was opened from the course page, so hop back past it to the list
                string route = IsEditing ? Routes.BackTwice : Routes.Back;
                await _navigation.GoToAsync(route, new Dictionary<string, object> { { QueryKeys.SavedCourse, saved } });
            }
            catch (ApiValidationException exception)
            {
                ValidationTitle = "The server said no";
                ValidationMessage = string.Join(Environment.NewLine, exception.Messages);
            }
            catch (ApiRequestException exception)
            {
                ValidationTitle = "Couldn't save";
                ValidationMessage = exception.Message;
                CanTryAgain = true;
            }
            catch (LoginCancelledException exception)
            {
                ValidationTitle = "Not signed in";
                ValidationMessage = exception.Message;
            }
            finally
            {
                IsSaving = false;
            }
        }
    }
}
