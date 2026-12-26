using System.Collections.ObjectModel;
using System.Globalization;
using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.PageModels
{
    /// <summary>One link card on the Hub tab: a Mid-State site with its name, what it's for, and its color.</summary>
    public class CampusPortalItem
    {
        /// <summary>The site's name on the card.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>The small group label, like "Collaboration".</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>One line on what the site is for.</summary>
        public string Description { get; set; } = string.Empty;
        /// <summary>Where tapping the card goes.</summary>
        public string Url { get; set; } = string.Empty;
        /// <summary>The card's pastel color as a hex code. Mint unless set.</summary>
        public string AccentHex { get; set; } = "#9fe0bd";

        /// <summary>That hex code turned into a color the page can use.</summary>
        public Color AccentTint => Color.FromArgb(AccentHex);
        /// <summary>The same color as a brush, for borders and fills.</summary>
        public Brush AccentBrush => new SolidColorBrush(AccentTint);
    }

    /// <summary>
    /// The Mid-State Hub tab: quick links to the school's sites, plus a syllabus importer
    /// that turns pasted lines into assignments for one of the courses.
    /// </summary>
    public class MidStateHubPageModel : BaseViewModel
    {
        // /* ---------- services ---------- */

        private readonly ICourseRepository _courseRepository;
        private readonly IAuthService _authService;

        // /* ---------- lists and buttons ---------- */

        /// <summary>The link cards at the top of the tab.</summary>
        public ObservableCollection<CampusPortalItem> Portals { get; }
        /// <summary>The courses, for the course picker.</summary>
        public ObservableCollection<Course> AvailableCourses { get; }

        /// <summary>The assignments pulled out of the pasted syllabus, waiting to be checked and imported.</summary>
        public ObservableCollection<Assignment> ParsedAssignments { get; }

        /// <summary>Opens a link card's site.</summary>
        public RelayCommand<string> OpenUrlCommand { get; }
        /// <summary>Opens or closes the course picker.</summary>
        public RelayCommand ToggleCoursePickerCommand { get; }
        /// <summary>Picks a course and closes the picker.</summary>
        public RelayCommand<Course> SelectCourseCommand { get; }
        /// <summary>Reads the pasted syllabus into a list of assignments.</summary>
        public RelayCommand ParseSyllabusCommand { get; }
        /// <summary>Saves the parsed assignments into the picked course. Only on when there's a course and something to import.</summary>
        public RelayCommand ImportSyllabusCommand { get; }

        // /* ---------- course picker ---------- */

        private Course? _selectedCourse;
        /// <summary>The course the imported assignments will go into.</summary>
        public Course? SelectedCourse
        {
            get => _selectedCourse;
            set
            {
                if (SetProperty(ref _selectedCourse, value))
                {
                    OnPropertyChanged(nameof(SelectedCourseDisplay));
                    ImportSyllabusCommand.RaiseCanExecuteChanged();
                }
            }
        }

        /// <summary>What the picker button says: the picked course, or a hint when there isn't one.</summary>
        public string SelectedCourseDisplay
        {
            get
            {
                if (SelectedCourse is not null)
                    return $"{SelectedCourse.CourseCode} - {SelectedCourse.Name}";

                return HasNoCourses ? NoCoursesText : "Tap to pick a course...";
            }
        }

        private bool _needsSignIn;

        /// <summary>Why the picker is empty: nobody's signed in, or there's nothing in the list yet.</summary>
        public string NoCoursesText => _needsSignIn
            ? "Sign in on the Courses tab to see your courses here."
            : "No courses yet. Add one on the Courses tab, then come back.";

        /// <summary>True when there are no courses yet, so the picker can say to add one first.</summary>
        public bool HasNoCourses => AvailableCourses.Count == 0;

        private bool _isCoursePickerOpen;
        /// <summary>True while the course picker card is open.</summary>
        public bool IsCoursePickerOpen
        {
            get => _isCoursePickerOpen;
            set => SetProperty(ref _isCoursePickerOpen, value);
        }

        // /* ---------- syllabus importer state ---------- */

        private string _syllabusRawText = string.Empty;
        /// <summary>
        /// The pasted syllabus text. Changing it clears the parsed list,
        /// so an import never uses a list that doesn't match what's in the box.
        /// </summary>
        public string SyllabusRawText
        {
            get => _syllabusRawText;
            set
            {
                if (SetProperty(ref _syllabusRawText, value))
                    ParsedAssignments.Clear();
            }
        }

        /// <summary>True when there's a parsed list to show.</summary>
        public bool HasParsedAssignments => ParsedAssignments.Count > 0;

        // true while an import is saving, so the Import button can't be hit twice
        private bool _isImporting;

        private string _importStatusMessage = string.Empty;
        /// <summary>The line under the importer saying what happened (found 5, imported 5, couldn't open...).</summary>
        public string ImportStatusMessage
        {
            get => _importStatusMessage;
            set
            {
                if (SetProperty(ref _importStatusMessage, value))
                    OnPropertyChanged(nameof(HasImportStatusMessage));
            }
        }

        /// <summary>True when there's a status line to show.</summary>
        public bool HasImportStatusMessage => !string.IsNullOrWhiteSpace(ImportStatusMessage);

        private bool _isImportError;
        /// <summary>True when the status line is bad news, so it shows in the error color.</summary>
        public bool IsImportError
        {
            get => _isImportError;
            set => SetProperty(ref _isImportError, value);
        }

        // /* ---------- setup ---------- */

        /// <summary>Takes the services, fills in the link cards, and wires up the buttons.</summary>
        public MidStateHubPageModel(ICourseRepository courseRepository, IAuthService authService)
        {
            _courseRepository = courseRepository;
            _authService = authService;

            AvailableCourses = new ObservableCollection<Course>();
            ParsedAssignments = new ObservableCollection<Assignment>();

            // the school sites, each with its own pastel so the cards are easy to tell apart
            Portals = new ObservableCollection<CampusPortalItem>
            {
                new()
                {
                    Name = "Blackboard Learn / Ultra",
                    Category = "LMS & Classes",
                    Description = "Mid-State course modules, assignment dropboxes, syllabus, and grades.",
                    Url = "https://mstc.blackboard.com",
                    AccentHex = "#9fe0bd"
                },
                new()
                {
                    Name = "Microsoft Teams",
                    Category = "Collaboration",
                    Description = "MSTC class channels, study sessions, and instructor office hours.",
                    Url = "https://teams.microsoft.com",
                    AccentHex = "#a3cbee"
                },
                new()
                {
                    Name = "Jira Software",
                    Category = "Collaboration",
                    Description = "Sprint planning boards, project backlogs, and issue tracking.",
                    Url = "https://www.atlassian.com/software/jira",
                    AccentHex = "#c3b0f2"
                },
                new()
                {
                    Name = "Mid-State Engage",
                    Category = "Student Life",
                    Description = "Campus events, PTK Beta Chi Theta meetings, and student organizations.",
                    Url = "https://mstc.campuslabs.com/engage/",
                    AccentHex = "#f2e3a6"
                },
                new()
                {
                    Name = "Microsoft MyApps (SSO)",
                    Category = "Portals & Admin",
                    Description = "Single sign-on launcher for Office 365, student email, and OneDrive.",
                    Url = "https://myapps.microsoft.com",
                    AccentHex = "#ffcfa6"
                },
                new()
                {
                    Name = "MyMSTC Student Center",
                    Category = "Portals & Admin",
                    Description = "Course registration, transcripts, financial aid, and billing.",
                    Url = "https://myportal.mywilm.com/psc/MSTC/EMPLOYEE/EMPL/c/NUI_FRAMEWORK.PT_LANDINGPAGE.GBL",
                    AccentHex = "#f6adbf"
                }
            };

            OpenUrlCommand = new RelayCommand<string>(url => _ = OpenPortalAsync(url));

            ToggleCoursePickerCommand = new RelayCommand(() =>
            {
                // nothing to pick yet? try loading the courses while the picker opens
                if (!IsCoursePickerOpen && AvailableCourses.Count == 0)
                    _ = LoadCoursesAsync();

                IsCoursePickerOpen = !IsCoursePickerOpen;
            });

            SelectCourseCommand = new RelayCommand<Course>(course =>
            {
                if (course is not null)
                    SelectedCourse = course;

                IsCoursePickerOpen = false;
            });

            ParseSyllabusCommand = new RelayCommand(ParseSyllabus);

            ImportSyllabusCommand = new RelayCommand(() => _ = ImportSyllabusAsync(), CanImport);

            // the list fills and empties from a few places, so react to it here instead of in each one
            ParsedAssignments.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(HasParsedAssignments));
                ImportSyllabusCommand.RaiseCanExecuteChanged();
            };
        }

        // /* ---------- loading courses and opening links ---------- */

        /// <summary>
        /// Reloads the course picker. Keeps the same course picked if it's still there,
        /// otherwise picks the first one. The page calls this every time the tab shows.
        /// </summary>
        public async Task LoadCoursesAsync()
        {
            Guid? accountId = _authService.AccountId;

            // somebody else is signed in now (or nobody is), so clear out what the last person had here
            if (accountId != _shownAccountId)
            {
                _shownAccountId = accountId;
                IsCoursePickerOpen = false;
                SyllabusRawText = string.Empty;
                ImportStatusMessage = string.Empty;
                ShowCourses(new List<Course>());
            }

            try
            {
                List<Course> courses = await _courseRepository.GetCoursesAsync();

                // they switched while this was loading. the next load is already the right one
                if (accountId != _authService.AccountId)
                    return;

                _needsSignIn = false;
                ShowCourses(courses);
            }
            catch (AuthenticationRequiredException)
            {
                // nothing's broken, there's just nobody signed in. the picker says so
                _needsSignIn = true;
                ShowCourses(new List<Course>());
            }
            catch (ApiRequestException exception)
            {
                ShowStatus(exception.Message, isError: true);
            }
            catch (Exception)
            {
                ShowStatus("Couldn't load your courses. Try switching tabs again.", isError: true);
            }
        }

        // whose courses are in the picker right now
        private Guid? _shownAccountId;

        /// <summary>Fills the picker, and keeps the same course picked when it's still there.</summary>
        private void ShowCourses(List<Course> courses)
        {
            int? previousCourseId = SelectedCourse?.ID;

            AvailableCourses.Clear();
            foreach (Course loadedCourse in courses)
                AvailableCourses.Add(loadedCourse);

            SelectedCourse = AvailableCourses.FirstOrDefault(availableCourse => availableCourse.ID == previousCourseId)
                ?? AvailableCourses.FirstOrDefault();

            OnPropertyChanged(nameof(HasNoCourses));
            OnPropertyChanged(nameof(NoCoursesText));
            OnPropertyChanged(nameof(SelectedCourseDisplay));
        }

        /// <summary>Opens a link card's site in the browser.</summary>
        private async Task OpenPortalAsync(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;

            try
            {
                await Launcher.Default.OpenAsync(new Uri(url));
            }
            catch (Exception)
            {
                ShowStatus("Couldn't open that link.", isError: true);
            }
        }

        // /* ---------- reading and importing the syllabus ---------- */

        /// <summary>Import only works with a course picked, something parsed, and no import already running.</summary>
        private bool CanImport() => SelectedCourse is not null && ParsedAssignments.Count > 0 && !_isImporting;

        /// <summary>
        /// Turns each pasted line into an assignment. A line looks like
        /// "title | due date | points", and only the title is required.
        /// </summary>
        private void ParseSyllabus()
        {
            if (string.IsNullOrWhiteSpace(SyllabusRawText))
            {
                ShowStatus("Paste at least one syllabus line to parse.", isError: true);
                return;
            }

            string[] lines = SyllabusRawText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            List<Assignment> parsedAssignments = new List<Assignment>();

            foreach (string line in lines)
            {
                string[] parts = line.Split('|', StringSplitOptions.TrimEntries);
                string title = parts[0];
                if (string.IsNullOrWhiteSpace(title))
                    continue;

                // no date, or one that won't read? give it 5 days so it still lands on the list
                DateTime dueDate = parts.Length > 1 && DateTime.TryParse(parts[1], out DateTime parsedDate)
                    ? parsedDate
                    : DateTime.Today.AddDays(5);

                // keep only the digits and dots, so "50 pts" still reads as 50. no points = 50
                string pointsText = parts.Length > 2
                    ? new string(parts[2].Where(character => char.IsDigit(character) || character == '.').ToArray())
                    : string.Empty;
                double pointsPossible = double.TryParse(pointsText, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedPoints) && parsedPoints > 0
                    ? parsedPoints
                    : 50;

                parsedAssignments.Add(new Assignment
                {
                    // a random number so each new row gets its own ID
                    ID = Random.Shared.Next(10000, 999999),
                    Title = title,
                    Type = AssignmentType.Homework,
                    DueDate = dueDate,
                    PointsPossible = pointsPossible,
                    Notes = "Imported from mstc.blackboard.com schedule"
                });
            }

            ParsedAssignments.Clear();

            if (parsedAssignments.Count == 0)
            {
                ShowStatus("Couldn't find any valid assignment titles to parse.", isError: true);
                return;
            }

            foreach (Assignment parsedAssignment in parsedAssignments)
                ParsedAssignments.Add(parsedAssignment);

            ShowStatus($"Found {ParsedAssignments.Count} assignment(s). Check them, then hit Import.", isError: false);
        }

        /// <summary>Saves the parsed assignments into the picked course (after a login if needed) and says how it went.</summary>
        private async Task ImportSyllabusAsync()
        {
            Course? targetCourse = SelectedCourse;
            List<Assignment> importedAssignments = ParsedAssignments.ToList();

            if (targetCourse is null || importedAssignments.Count == 0)
                return;

            _isImporting = true;
            ImportSyllabusCommand.RaiseCanExecuteChanged();

            try
            {
                if (!_authService.IsSignedIn && !await _authService.RequestLoginAsync())
                    throw new LoginCancelledException();

                // a different person just signed in, and this course isn't theirs
                if (_authService.AccountId != _shownAccountId)
                {
                    await LoadCoursesAsync();
                    ShowStatus("You switched accounts. Pick one of your own courses, then paste it again.", isError: true);
                    return;
                }

                // saved on this phone for now, the API can't store assignments yet
                AssignmentImportResult result = await _courseRepository.SaveAssignmentsLocalAsync(targetCourse.ID, importedAssignments);

                // add them to the course we already have in memory too, so other pages see them without a reload
                foreach (Assignment addedAssignment in result.AddedAssignments)
                {
                    if (!targetCourse.Assignments.Contains(addedAssignment))
                        targetCourse.Assignments.Add(addedAssignment);
                }

                SyllabusRawText = string.Empty;

                string skippedNote = result.SkippedCount > 0 ? $" ({result.SkippedCount} duplicate(s) skipped)" : string.Empty;
                ShowStatus(
                    result.AddedCount > 0
                        ? $"Imported {result.AddedCount} assignment(s) to {targetCourse.Name}{skippedNote}."
                        : $"Nothing new: all {result.SkippedCount} were already in {targetCourse.Name}.",
                    isError: false);
            }
            catch (Exception exception) when (exception is ApiRequestException or LoginCancelledException)
            {
                ShowStatus(exception.Message, isError: true);
            }
            catch (Exception)
            {
                ShowStatus("Couldn't save the assignments on this phone. Try again.", isError: true);
            }
            finally
            {
                _isImporting = false;
                ImportSyllabusCommand.RaiseCanExecuteChanged();
            }
        }

        // /* ---------- helpers ---------- */

        /// <summary>Puts a message on the status line, in the error color or not.</summary>
        private void ShowStatus(string message, bool isError)
        {
            IsImportError = isError;
            ImportStatusMessage = message;
        }
    }
}
