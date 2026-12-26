using System.Collections.ObjectModel;
using System.Globalization;
using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Offline;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The home screen's brain: the course list, search, the GPA card, the starting GPA box,
    /// the what-if simulator, delete confirm, and the offline "waiting to sync" card.
    /// The page itself only binds to what's in here.
    /// </summary>
    public class CourseListPageModel : BaseViewModel, IQueryAttributable
    {
        // /* ---------- services this page leans on ---------- */

        private readonly IAuthService _authService;
        private readonly GpaCalculatorService _gpaCalculator;
        private readonly GpaSimulatorService _gpaSimulator;
        private readonly ICourseRepository _courseRepository;
        private readonly IGpaProfileRepository _gpaProfileRepository;
        private readonly IThemeService _themeService;
        private readonly INavigationService _navigationService;
        private readonly ISyncService _syncService;
        private readonly IPhotoService _photoService;
        private readonly IReminderService _reminderService;

        // /* ---------- setup ---------- */

        /// <summary>Dependency injection hands over every service, then this wires up the commands and starts the first load.</summary>
        public CourseListPageModel(GpaCalculatorService gpaCalculator, GpaSimulatorService gpaSimulator, ICourseRepository courseRepository, IGpaProfileRepository gpaProfileRepository, IThemeService themeService, INavigationService navigationService, CourseListPageModelServices services)
        {
            // unpack the bag of side services into the same fields the rest of the file already uses
            _authService = services.AuthService;
            _syncService = services.SyncService;
            _photoService = services.PhotoService;
            _reminderService = services.ReminderService;

            SyncCommand = new RelayCommand(() => _ = SyncAsync());
            DiscardProblemsCommand = new RelayCommand(() => _ = DiscardProblemsAsync());

            // the waiting list can change from other pages (a save on the add page),
            // so listen for it instead of guessing when to refresh the card
            _syncService.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(RaiseSyncProperties);
            _gpaCalculator = gpaCalculator;
            _gpaSimulator = gpaSimulator;
            _courseRepository = courseRepository;
            _gpaProfileRepository = gpaProfileRepository;
            _themeService = themeService;
            _navigationService = navigationService;

            Courses = new ObservableCollection<Course>();
            FilteredCourses = new ObservableCollection<Course>();
            SimulatedAssignments = new ObservableCollection<SimulatedAssignmentItem>();
            SimulatedCourseResults = new ObservableCollection<SimulatedCourseResult>();

            LoadCoursesCommand = new RelayCommand(() => _ = LoadCoursesAsync(forceReload: false));
            RefreshCommand = new RelayCommand(() => _ = LoadCoursesAsync(forceReload: true));
            CourseSelectedCommand = new RelayCommand<Course>(OnCourseSelected);
            AddCourseCommand = new RelayCommand(() => _ = _navigationService.GoToAsync(Routes.AddCourse));

            DeleteCourseCommand = new RelayCommand<Course>(course =>
            {
                PendingDeleteCourse = course;
                IsConfirmingDelete = true;
            });
            ConfirmDeleteCommand = new RelayCommand(() =>
            {
                IsConfirmingDelete = false;
                _ = RemoveCourseAsync(PendingDeleteCourse);
                PendingDeleteCourse = null;
            });
            CancelDeleteCommand = new RelayCommand(() =>
            {
                IsConfirmingDelete = false;
                PendingDeleteCourse = null;
            });

            ToggleStartingGpaCommand = new RelayCommand(() => IsEditingStartingGpa = !IsEditingStartingGpa);
            SaveStartingGpaCommand = new RelayCommand(() => _ = SaveStartingGpaAsync());
            ClearSearchCommand = new RelayCommand(() => SearchQuery = string.Empty);

            ToggleSimulatorCommand = new RelayCommand(() => _ = ToggleSimulatorAsync());
            ApplyPresetScenarioCommand = new RelayCommand<string>(ApplyPresetScenario);

            AuthCommand = new RelayCommand(() => _ = ToggleSignInAsync());
            _authService.SignInChanged += (_, _) => OnSignInChanged();

            _ = LoadCoursesAsync(forceReload: false);
        }

        // /* ---------- sign in ---------- */

        /// <summary>What the sign in button says right now.</summary>
        public string AuthButtonText => _authService.IsSignedIn ? "Sign out" : "Sign in";

        /// <summary>
        /// True when someone is logged in. GPA, grades and the what-if simulator only show
        /// when this is true, cuz they belong to somebody.
        /// </summary>
        public bool IsSignedIn => _authService.IsSignedIn;

        private bool _needsSignIn;
        /// <summary>
        /// True when the courses are hidden until somebody signs in. Not the same as "signed out":
        /// with login turned off on the server there's nobody to sign in as, and the list just shows.
        /// </summary>
        public bool NeedsSignIn
        {
            get => _needsSignIn;
            set
            {
                if (SetProperty(ref _needsSignIn, value))
                    OnPropertyChanged(nameof(ShowSyncCard));
            }
        }

        /// <summary>Somebody signed in or out: wipe the last person off the screen, then load the new one's courses.</summary>
        private void OnSignInChanged()
        {
            // the event can come from any thread, and all of this is on screen
            MainThread.BeginInvokeOnMainThread(() =>
            {
                OnPropertyChanged(nameof(AuthButtonText));
                OnPropertyChanged(nameof(IsSignedIn));

                ForgetEverythingOnScreen();
                NeedsSignIn = !_authService.IsSignedIn;

                if (_authService.IsSignedIn)
                    _ = LoadCoursesAsync(forceReload: true);
            });
        }

        /// <summary>Clears courses, grades, GPA boxes and messages, so none of it is there for the next person.</summary>
        private void ForgetEverythingOnScreen()
        {
            // a load that's still running belongs to the last person. a new number makes it get ignored
            _latestLoadNumber++;
            _hasLoaded = false;
            IsBusy = false;

            IsSimulatorOpen = false;
            SimulatedAssignments.Clear();
            SimulatedCourseResults.Clear();
            HasSimulatedAssignments = false;

            IsConfirmingDelete = false;
            PendingDeleteCourse = null;

            _startingGpa = 0;
            _startingCredits = 0;
            StartingGpaInput = string.Empty;
            StartingCreditsInput = string.Empty;
            IsEditingStartingGpa = false;

            SearchQuery = string.Empty;
            SyncMessage = string.Empty;
            ErrorMessage = string.Empty;

            Courses.Clear();
            RecalculateGpa();
        }

        /// <summary>One button does both: signed in = sign out, signed out = open the login page.</summary>
        private async Task ToggleSignInAsync()
        {
            if (_authService.IsSignedIn)
                await _authService.SignOutAsync();
            else
                await _authService.RequestLoginAsync();
        }

        // /* ---------- the course list and search ---------- */

        private ObservableCollection<Course> _courses = new();
        public ObservableCollection<Course> Courses
        {
            get => _courses;
            set => SetProperty(ref _courses, value);
        }

        /// <summary>The courses that match the search box. This is what the list on screen shows.</summary>
        public ObservableCollection<Course> FilteredCourses { get; }

        /// <summary>One slider per upcoming assignment in the what-if simulator.</summary>
        public ObservableCollection<SimulatedAssignmentItem> SimulatedAssignments { get; }

        // one line per course the simulator touches: "CS-160: B to A- (91%)"
        public ObservableCollection<SimulatedCourseResult> SimulatedCourseResults { get; }

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    OnPropertyChanged(nameof(HasSearchQuery));
                    ApplyFilter();
                }
            }
        }

        public bool HasSearchQuery => !string.IsNullOrWhiteSpace(SearchQuery);

        // /* ---------- what-if simulator state ---------- */

        private bool _isSimulatorOpen;
        public bool IsSimulatorOpen
        {
            get => _isSimulatorOpen;
            set => SetProperty(ref _isSimulatorOpen, value);
        }

        // false = nothing upcoming to play with, so the panel shows an
        // explanation instead of buttons that look like they do nothing
        private bool _hasSimulatedAssignments;
        public bool HasSimulatedAssignments
        {
            get => _hasSimulatedAssignments;
            set => SetProperty(ref _hasSimulatedAssignments, value);
        }

        // the percent the last preset button set everything to. null once a
        // slider gets moved by hand, because then it's a custom mix of scores
        private double? _scenarioPercent;
        private double? ScenarioPercent
        {
            get => _scenarioPercent;
            set
            {
                if (SetProperty(ref _scenarioPercent, value))
                    OnPropertyChanged(nameof(ScenarioText));
            }
        }

        /// <summary>The line under the scenario buttons, so it's clear what mix is showing.</summary>
        public string ScenarioText => ScenarioPercent.HasValue
            ? $"Scenario: {ScenarioPercent.Value:0}% on every upcoming assignment"
            : "Scenario: your own scores";

        private double _projectedGpa;
        public double ProjectedGpa
        {
            get => _projectedGpa;
            set
            {
                if (SetProperty(ref _projectedGpa, value))
                    OnPropertyChanged(nameof(GpaDeltaText));
            }
        }

        private GpaStatus _projectedStatus;
        public GpaStatus ProjectedStatus
        {
            get => _projectedStatus;
            set => SetProperty(ref _projectedStatus, value);
        }

        /// <summary>How far the what-if GPA moved from the real one, like "+0.12".</summary>
        public string GpaDeltaText
        {
            get
            {
                double difference = ProjectedGpa - CurrentGpa;
                if (difference > 0.005) return $"+{difference:F2}";
                if (difference < -0.005) return $"{difference:F2}";
                return "\u00B10.00";
            }
        }

        // /* ---------- the GPA card ---------- */

        private double _currentGpa;
        public double CurrentGpa
        {
            get => _currentGpa;
            set
            {
                if (SetProperty(ref _currentGpa, value))
                    OnPropertyChanged(nameof(GpaDeltaText));
            }
        }

        private GpaStatus _status;
        public GpaStatus Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        // /* ---------- loading ---------- */

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private bool _hasLoaded;

        // goes up with every load. only the newest one gets to touch the screen
        private int _latestLoadNumber;

        // true while a preset button is setting every slider, so the math
        // runs once at the end instead of once per slider
        private bool _isApplyingPreset;

        // ---- offline mode: the "waiting to sync" card ----

        /// <summary>The card shows when we're offline, something is waiting, or the last sync has news.</summary>
        public bool ShowSyncCard => !NeedsSignIn && (_syncService.IsOffline || _syncService.PendingCount > 0 || HasSyncMessage);

        public string SyncTitle => _syncService.PendingCount switch
        {
            0 => _syncService.IsOffline ? "You're offline" : "Sync",
            1 => "1 change waiting to sync",
            _ => $"{_syncService.PendingCount} changes waiting to sync"
        };

        public string SyncDetail => _syncService.IsOffline
            ? "Can't reach the server, so this is the copy saved on this device. Anything you change is kept here and sent later."
            : "Saved on this device. Tap Sync Now to send it to the server.";

        public bool CanSync => _syncService.PendingCount > 0;

        public bool HasSyncProblems => _syncService.Problems.Count > 0;

        private bool _isSyncing;
        public bool IsSyncing
        {
            get => _isSyncing;
            set => SetProperty(ref _isSyncing, value);
        }

        // what the last sync did, in plain words
        private string _syncMessage = string.Empty;
        public string SyncMessage
        {
            get => _syncMessage;
            set
            {
                SetProperty(ref _syncMessage, value);
                OnPropertyChanged(nameof(HasSyncMessage));
                OnPropertyChanged(nameof(ShowSyncCard));
            }
        }

        public bool HasSyncMessage => !string.IsNullOrEmpty(SyncMessage);

        public RelayCommand SyncCommand { get; }
        public RelayCommand DiscardProblemsCommand { get; }

        /// <summary>Tells the page every sync card property may have changed, since they all read from the same waiting list.</summary>
        private void RaiseSyncProperties()
        {
            OnPropertyChanged(nameof(ShowSyncCard));
            OnPropertyChanged(nameof(SyncTitle));
            OnPropertyChanged(nameof(SyncDetail));
            OnPropertyChanged(nameof(CanSync));
            OnPropertyChanged(nameof(HasSyncProblems));
        }

        /// <summary>Sends the waiting list to the server, then reloads so real IDs replace the temporary ones.</summary>
        private async Task SyncAsync()
        {
            if (IsSyncing)
                return;

            IsSyncing = true;
            SyncMessage = string.Empty;

            try
            {
                // sending changes is a write, so it needs a login like any other save.
                // signed out? the login page opens and the sync carries on after
                SyncResult result = await _authService.RunWriteAsync(() => _syncService.SyncAsync());
                SyncMessage = DescribeSync(result);

                // pull the list again so real IDs and server values replace the temporary ones
                await LoadCoursesAsync(forceReload: true);
            }
            catch (LoginCancelledException)
            {
                SyncMessage = "Sign in to send your changes. They're still safe on this device.";
            }
            finally
            {
                IsSyncing = false;
                RaiseSyncProperties();
            }
        }

        /// <summary>Turns what the sync did into a plain sentence for the card.</summary>
        private string DescribeSync(SyncResult result)
        {
            if (result.StillOffline)
                return $"Still can't reach the server. {Count(result.StillWaitingCount + result.ProblemCount, "change")} safe on this device. Try again in a bit.";

            if (result.ProblemCount > 0)
                return $"{Count(result.SentCount, "change")} sent. The server turned down {result.ProblemCount}:{Environment.NewLine}{string.Join(Environment.NewLine, _syncService.Problems)}";

            return $"All caught up. {Count(result.SentCount, "change")} sent.";
        }

        /// <summary>"1 change" or "3 changes", so the card never says "1 changes".</summary>
        private static string Count(int number, string word) => number == 1 ? $"1 {word}" : $"{number} {word}s";

        /// <summary>Throws away the changes the server turned down, so they stop sitting on the card.</summary>
        private async Task DiscardProblemsAsync()
        {
            int removed = await _syncService.DiscardProblemsAsync();
            SyncMessage = $"Threw away {Count(removed, "change")} the server wouldn't take.";
            await LoadCoursesAsync(forceReload: true);
        }

        // /* ---------- starting GPA (past semesters, transfer credits) ---------- */

        private double _startingGpa;
        private double _startingCredits;

        private bool _isEditingStartingGpa;
        public bool IsEditingStartingGpa
        {
            get => _isEditingStartingGpa;
            set => SetProperty(ref _isEditingStartingGpa, value);
        }

        // typing in a box wipes that box's error so the pink goes away while fixing it
        private string _startingGpaInput = string.Empty;
        public string StartingGpaInput
        {
            get => _startingGpaInput;
            set
            {
                if (SetProperty(ref _startingGpaInput, value))
                    StartingGpaError = string.Empty;
            }
        }

        private string _startingCreditsInput = string.Empty;
        public string StartingCreditsInput
        {
            get => _startingCreditsInput;
            set
            {
                if (SetProperty(ref _startingCreditsInput, value))
                    StartingCreditsError = string.Empty;
            }
        }

        private string _startingGpaError = string.Empty;
        public string StartingGpaError
        {
            get => _startingGpaError;
            set => SetProperty(ref _startingGpaError, value);
        }

        private string _startingCreditsError = string.Empty;
        public string StartingCreditsError
        {
            get => _startingCreditsError;
            set => SetProperty(ref _startingCreditsError, value);
        }

        // /* ---------- delete confirm and errors ---------- */

        private bool _isConfirmingDelete;
        public bool IsConfirmingDelete
        {
            get => _isConfirmingDelete;
            set => SetProperty(ref _isConfirmingDelete, value);
        }

        private Course? _pendingDeleteCourse;
        public Course? PendingDeleteCourse
        {
            get => _pendingDeleteCourse;
            set => SetProperty(ref _pendingDeleteCourse, value);
        }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                SetProperty(ref _errorMessage, value);
                OnPropertyChanged(nameof(HasError));
            }
        }

        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        // /* ---------- commands the page binds to ---------- */

        public RelayCommand LoadCoursesCommand { get; }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand AuthCommand { get; }
        public RelayCommand<Course> CourseSelectedCommand { get; }
        public RelayCommand AddCourseCommand { get; }
        public RelayCommand<Course> DeleteCourseCommand { get; }
        public RelayCommand ConfirmDeleteCommand { get; }
        public RelayCommand CancelDeleteCommand { get; }
        public RelayCommand ToggleStartingGpaCommand { get; }
        public RelayCommand SaveStartingGpaCommand { get; }
        public RelayCommand ClearSearchCommand { get; }
        public RelayCommand ToggleSimulatorCommand { get; }
        public RelayCommand<string> ApplyPresetScenarioCommand { get; }

        // /* ---------- coming back from other pages ---------- */

        /// <summary>
        /// Shell hands this whatever the last page passed back (a saved or deleted course),
        /// so the list updates without a full reload.
        /// </summary>
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue(QueryKeys.SavedCourse, out object? saved) && saved is Course savedCourse)
            {
                ShowSavedCourse(savedCourse);
                query.Remove(QueryKeys.SavedCourse);
            }

            if (query.TryGetValue(QueryKeys.DeletedCourse, out object? deleted) && deleted is Course deletedCourse)
            {
                _ = ShowDeletedCourseAsync(deletedCourse);
                query.Remove(QueryKeys.DeletedCourse);
            }
        }

        // /* ---------- loading and changing courses ---------- */

        /// <summary>Loads courses and the starting GPA. Skips the trip if it already loaded, unless forceReload says go anyway.</summary>
        private async Task LoadCoursesAsync(bool forceReload)
        {
            if (_hasLoaded && !forceReload)
            {
                IsBusy = false;
                return;
            }

            int loadNumber = ++_latestLoadNumber;
            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                List<Course> courses = await _courseRepository.GetCoursesAsync();
                GpaProfile profile = await _gpaProfileRepository.GetProfileAsync();

                // ObservableCollection changes must happen on the main thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // somebody signed out or in while this was loading, so these aren't theirs to see
                    if (loadNumber != _latestLoadNumber)
                        return;

                    NeedsSignIn = false;
                    _hasLoaded = true;

                    Courses.Clear();
                    foreach (Course course in courses)
                        Courses.Add(course);

                    _startingGpa = profile.StartingGpa;
                    _startingCredits = profile.StartingCredits;
                    StartingGpaInput = _startingCredits > 0 ? _startingGpa.ToString("0.##") : string.Empty;
                    StartingCreditsInput = _startingCredits > 0 ? _startingCredits.ToString("0.##") : string.Empty;

                    RecalculateGpa();
                    RaiseSyncProperties();
                });
            }
            catch (AuthenticationRequiredException)
            {
                if (loadNumber != _latestLoadNumber)
                    return;

                // signed out, or the login ran out. sign out all the way so nothing half works
                NeedsSignIn = true;
                await _authService.SignOutAsync();
            }
            catch (Exception)
            {
                if (loadNumber == _latestLoadNumber)
                    ErrorMessage = "Couldn't load your courses. Check that the API is running and try again.";
            }
            finally
            {
                if (loadNumber == _latestLoadNumber)
                    IsBusy = false;
            }
        }

        /// <summary>Drops a saved course into the list, replacing the old copy if it was already there.</summary>
        private void ShowSavedCourse(Course course)
        {
            // ObservableCollection changes must happen on the main thread
            MainThread.BeginInvokeOnMainThread(() =>
            {
                int index = IndexOf(course.ID);
                if (index >= 0)
                    Courses[index] = course;
                else
                    Courses.Add(course);

                ErrorMessage = string.Empty;
                RecalculateGpa();

                if (course.IsPendingSync)
                    SyncMessage = $"{course.CourseCode} is saved on this device. It goes to the server when you sync.";
            });
        }

        /// <summary>Takes a deleted course off the list and pops up a note that it's gone.</summary>
        private async Task ShowDeletedCourseAsync(Course course)
        {
            // ObservableCollection changes must happen on the main thread for CollectionView to update
            MainThread.BeginInvokeOnMainThread(() =>
            {
                int index = IndexOf(course.ID);
                if (index >= 0)
                    Courses.RemoveAt(index);

                RecalculateGpa();
            });

            await _navigationService.ShowAlertAsync("Removed", $"{course.CourseCode} was removed.");
        }

        /// <summary>Deletes a course (asks for a login first if needed), then cleans up its reminders and photos.</summary>
        public async Task RemoveCourseAsync(Course? course)
        {
            if (course is null)
                return;

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                await _authService.RunWriteAsync(async () =>
                {
                    await _courseRepository.DeleteCourseAsync(course.ID);
                    return true;
                });
            }
            catch (Exception exception) when (exception is ApiRequestException or LoginCancelledException)
            {
                ErrorMessage = exception.Message;
                IsBusy = false;
                return;
            }

            // the course is gone, so its reminders and photos go with it
            foreach (Assignment assignment in course.Assignments)
            {
                _reminderService.Cancel(assignment);
                _photoService.Delete(assignment.PhotoFileName);
            }

            IsBusy = false;
            await ShowDeletedCourseAsync(course);
        }

        /// <summary>Checks both starting GPA boxes and saves them. Both empty = clear it out.</summary>
        private async Task SaveStartingGpaAsync()
        {
            string? gpaText = StartingGpaInput?.Trim();
            string? creditsText = StartingCreditsInput?.Trim();

            StartingGpaError = string.Empty;
            StartingCreditsError = string.Empty;

            // both boxes empty = clear the starting GPA
            if (string.IsNullOrEmpty(gpaText) && string.IsNullOrEmpty(creditsText))
            {
                _startingGpa = 0;
                _startingCredits = 0;
                await _gpaProfileRepository.SaveProfileAsync(new GpaProfile { StartingGpa = 0, StartingCredits = 0 });
                RecalculateGpa();
                IsEditingStartingGpa = false;
                return;
            }

            // check both boxes so every bad one lights up at the same time
            bool isGpaValid = double.TryParse(gpaText, out double gpa) && gpa >= 0 && gpa <= 4.0;
            bool areCreditsValid = double.TryParse(creditsText, out double credits) && credits > 0;

            if (!isGpaValid)
                StartingGpaError = "GPA needs to be a number from 0.0 to 4.0.";

            if (!areCreditsValid)
                StartingCreditsError = "Credits needs to be a number greater than 0.";

            if (!isGpaValid || !areCreditsValid)
                return;

            _startingGpa = gpa;
            _startingCredits = credits;
            await _gpaProfileRepository.SaveProfileAsync(new GpaProfile { StartingGpa = gpa, StartingCredits = credits });

            RecalculateGpa();
            IsEditingStartingGpa = false;
        }

        /// <summary>Where a course sits in the list by its ID, or -1 if it isn't there.</summary>
        private int IndexOf(int courseId)
        {
            for (int courseIndex = 0; courseIndex < Courses.Count; courseIndex++)
            {
                if (Courses[courseIndex].ID == courseId)
                    return courseIndex;
            }

            return -1;
        }

        /// <summary>Rebuilds the on screen list from the search box. Matches name, course code or instructor.</summary>
        private void ApplyFilter()
        {
            FilteredCourses.Clear();

            string query = SearchQuery?.Trim().ToLowerInvariant() ?? string.Empty;

            foreach (Course course in Courses)
            {
                if (string.IsNullOrEmpty(query) ||
                    course.Name.ToLowerInvariant().Contains(query) ||
                    course.CourseCode.ToLowerInvariant().Contains(query) ||
                    course.Instructor.ToLowerInvariant().Contains(query))
                {
                    FilteredCourses.Add(course);
                }
            }
        }

        // /* ---------- what-if simulator ---------- */

        // open = grab the freshest assignments first, then build the sliders.
        // the Mid-State Hub saves imported assignments to a local file, and this
        // page loaded its courses long before that. without the refresh, the
        // simulator opened with nothing in it even right after an import
        private async Task ToggleSimulatorAsync()
        {
            if (IsSimulatorOpen)
            {
                IsSimulatorOpen = false;
                return;
            }

            foreach (Course course in Courses)
            {
                try
                {
                    course.Assignments = await _courseRepository.GetAssignmentsLocalAsync(course.ID);
                }
                catch (Exception)
                {
                    // can't read this course's file, so keep whatever it already had
                }
            }

            BuildSimulationItems();
            IsSimulatorOpen = true;
        }

        // one slider per assignment that isn't graded yet. worth 0 points = nothing
        // to simulate, so those stay out
        private void BuildSimulationItems()
        {
            SimulatedAssignments.Clear();

            foreach (Course course in Courses)
            {
                IEnumerable<Assignment> ungradedAssignments = course.Assignments.Where(GpaSimulatorService.IsStillUpcoming);

                foreach (Assignment assignment in ungradedAssignments)
                {
                    SimulatedAssignments.Add(new SimulatedAssignmentItem
                    {
                        AssignmentId = assignment.ID,
                        CourseId = course.ID,
                        CourseCode = course.CourseCode,
                        Title = assignment.Title,
                        PointsPossible = assignment.PointsPossible,
                        ExpectedPoints = GpaSimulatorService.PointsForPercent(assignment.PointsPossible, GpaSimulatorService.DefaultScenarioPercent),
                        OnScoreChanged = OnSimulatedScoreChanged
                    });
                }
            }

            HasSimulatedAssignments = SimulatedAssignments.Count > 0;
            ScenarioPercent = GpaSimulatorService.DefaultScenarioPercent;
            RecalculateSimulatedGpa();
        }

        // preset buttons: "what if I get X% on everything coming up?"
        private void ApplyPresetScenario(string? percentText)
        {
            if (!double.TryParse(percentText, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent))
                return;

            // every slider fires its own change. hold the math until they're all set
            _isApplyingPreset = true;
            try
            {
                foreach (SimulatedAssignmentItem simulatedAssignment in SimulatedAssignments)
                    simulatedAssignment.ExpectedPoints = GpaSimulatorService.PointsForPercent(simulatedAssignment.PointsPossible, percent);
            }
            finally
            {
                _isApplyingPreset = false;
            }

            ScenarioPercent = percent;
            RecalculateSimulatedGpa();
        }

        // a slider got dragged by hand, so it's no longer "X% on everything"
        private void OnSimulatedScoreChanged()
        {
            if (_isApplyingPreset)
                return;

            ScenarioPercent = null;
            RecalculateSimulatedGpa();
        }

        /// <summary>Hands the slider scores to the simulator service and shows what it came back with.</summary>
        private void RecalculateSimulatedGpa()
        {
            List<SimulatedScore> scores = SimulatedAssignments
                .Select(simulatedAssignment => new SimulatedScore(simulatedAssignment.CourseId, simulatedAssignment.ExpectedPoints, simulatedAssignment.PointsPossible))
                .ToList();

            GpaSimulation simulation = _gpaSimulator.Simulate(Courses, scores);

            // one line per course the sliders touched: "CS-160: B to A- (91%)"
            SimulatedCourseResults.Clear();
            foreach (SimulatedCourseGrade changedCourse in simulation.ChangedCourses)
            {
                SimulatedCourseResults.Add(new SimulatedCourseResult
                {
                    CourseCode = string.IsNullOrWhiteSpace(changedCourse.Course.CourseCode) ? changedCourse.Course.Name : changedCourse.Course.CourseCode,
                    CurrentGrade = changedCourse.Course.CurrentGrade,
                    ProjectedGrade = changedCourse.ProjectedGrade,
                    ProjectedPercent = changedCourse.ProjectedPercent
                });
            }

            ProjectedGpa = _gpaCalculator.CalculateGpa(simulation.SimulatedCourses, _startingGpa, _startingCredits);
            ProjectedStatus = _gpaCalculator.GetPtkStatus(ProjectedGpa);
        }

        // /* ---------- GPA card math ---------- */

        /// <summary>Redoes the real GPA after any change, recolors the theme, and keeps the simulator in step if it's open.</summary>
        private void RecalculateGpa()
        {
            ApplyFilter();

            // a starting GPA with 0 credits behind it blends in nothing, so one call covers both cases
            CurrentGpa = _gpaCalculator.CalculateGpa(Courses, _startingGpa, _startingCredits);
            Status = _gpaCalculator.GetPtkStatus(CurrentGpa);

            _themeService.ApplyGpaStatusTheme(Status);

            if (IsSimulatorOpen)
                RecalculateSimulatedGpa();
        }

        /// <summary>Opens the detail page for the tapped course.</summary>
        private void OnCourseSelected(Course? course)
        {
            if (course is null)
                return;

            _ = _navigationService.GoToAsync(
                Routes.CourseDetail,
                new Dictionary<string, object> { { QueryKeys.Course, course } });
        }
    }
}
