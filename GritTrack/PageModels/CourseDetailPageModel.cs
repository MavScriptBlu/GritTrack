using System.Collections.ObjectModel;
using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The course page: one course's info and its assignments, plus the assignment card
    /// (photo, reminder, done), edit, and delete with a confirm step.
    /// </summary>
    public class CourseDetailPageModel : BaseViewModel, IQueryAttributable
    {
        // /* ---------- services this page leans on ---------- */

        private readonly INavigationService _navigation;
        private readonly ICourseRepository _courseRepository;
        private readonly IAuthService _authService;
        private readonly IPhotoService _photoService;
        private readonly IReminderService _reminderService;

        // /* ---------- the course and page state ---------- */

        private Course _course = new();
        /// <summary>The course being shown. Starts empty until Shell hands one over.</summary>
        public Course Course
        {
            get => _course;
            set => SetProperty(ref _course, value);
        }

        private bool _isConfirmingDelete;
        /// <summary>True while the "are you sure?" delete card is open.</summary>
        public bool IsConfirmingDelete
        {
            get => _isConfirmingDelete;
            set => SetProperty(ref _isConfirmingDelete, value);
        }

        private bool _isBusy;
        /// <summary>True while a delete is on its way, so it can't fire twice.</summary>
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private string _errorMessage = string.Empty;
        /// <summary>What went wrong with the delete, in plain words.</summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                SetProperty(ref _errorMessage, value);
                OnPropertyChanged(nameof(HasError));
            }
        }

        /// <summary>True when there's an error to show.</summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        // /* ---------- assignments on this course ---------- */

        /// <summary>One row per assignment, soonest due first.</summary>
        public ObservableCollection<AssignmentRowItem> Assignments { get; } = new();

        /// <summary>True when the course has assignments to list.</summary>
        public bool HasAssignments => Assignments.Count > 0;
        /// <summary>True when it has none, so the page can show an empty message instead.</summary>
        public bool HasNoAssignments => Assignments.Count == 0;

        // /* ---------- the assignment card ---------- */

        // the assignment whose card is open (photo, reminder, done)
        private AssignmentRowItem? _selectedAssignment;
        /// <summary>The assignment whose card is open (photo, reminder, done).</summary>
        public AssignmentRowItem? SelectedAssignment
        {
            get => _selectedAssignment;
            set => SetProperty(ref _selectedAssignment, value);
        }

        private bool _isAssignmentSheetOpen;
        /// <summary>True while the assignment card is open.</summary>
        public bool IsAssignmentSheetOpen
        {
            get => _isAssignmentSheetOpen;
            set => SetProperty(ref _isAssignmentSheetOpen, value);
        }

        // true while the camera, gallery or a save is in progress
        private bool _isSheetBusy;
        /// <summary>True while the camera, gallery or a save is going, so the card's buttons don't stack up.</summary>
        public bool IsSheetBusy
        {
            get => _isSheetBusy;
            set => SetProperty(ref _isSheetBusy, value);
        }

        // what just happened on the card, good or bad ("Photo saved.", "Camera access is off...")
        private string _sheetMessage = string.Empty;
        /// <summary>The line on the card saying what just happened, good or bad.</summary>
        public string SheetMessage
        {
            get => _sheetMessage;
            set
            {
                SetProperty(ref _sheetMessage, value);
                OnPropertyChanged(nameof(HasSheetMessage));
            }
        }

        /// <summary>True when there's a card message to show.</summary>
        public bool HasSheetMessage => !string.IsNullOrEmpty(SheetMessage);

        // /* ---------- buttons ---------- */

        /// <summary>Opens the card for the tapped assignment.</summary>
        public RelayCommand<AssignmentRowItem> OpenAssignmentCommand { get; }
        /// <summary>Closes the assignment card.</summary>
        public RelayCommand CloseAssignmentCommand { get; }
        /// <summary>Takes a new photo with the camera.</summary>
        public RelayCommand TakePhotoCommand { get; }
        /// <summary>Picks a photo from the gallery.</summary>
        public RelayCommand PickPhotoCommand { get; }
        /// <summary>Takes the photo off the assignment.</summary>
        public RelayCommand RemovePhotoCommand { get; }
        /// <summary>Turns the due date reminder on or off.</summary>
        public RelayCommand ToggleReminderCommand { get; }
        /// <summary>Marks the assignment done or not done.</summary>
        public RelayCommand ToggleDoneCommand { get; }

        /// <summary>True when someone is logged in. The grade row hides when nobody is, same as the course list.</summary>
        public bool IsSignedIn => _authService.IsSignedIn;

        /// <summary>The back button.</summary>
        public RelayCommand GoBackCommand { get; }
        /// <summary>Opens the edit form with this course filled in.</summary>
        public RelayCommand EditCommand { get; }

        /// <summary>Opens the "are you sure?" card. Doesn't delete anything yet.</summary>
        public RelayCommand DeleteCommand { get; }
        /// <summary>Yes, delete it for real.</summary>
        public RelayCommand ConfirmDeleteCommand { get; }
        /// <summary>Never mind, close the card.</summary>
        public RelayCommand CancelDeleteCommand { get; }

        // /* ---------- setup ---------- */

        /// <summary>Takes the services and wires up every button.</summary>
        public CourseDetailPageModel(INavigationService navigation, ICourseRepository courseRepository, IAuthService authService, IPhotoService photoService, IReminderService reminderService)
        {
            _navigation = navigation;
            _courseRepository = courseRepository;
            _authService = authService;
            _photoService = photoService;
            _reminderService = reminderService;

            OpenAssignmentCommand = new RelayCommand<AssignmentRowItem>(row =>
            {
                if (row is null)
                    return;

                SelectedAssignment = row;
                SheetMessage = string.Empty;
                IsAssignmentSheetOpen = true;
            });
            CloseAssignmentCommand = new RelayCommand(() => IsAssignmentSheetOpen = false);

            // camera and gallery share everything except where the photo comes from
            TakePhotoCommand = new RelayCommand(() => _ = AttachPhotoAsync(_photoService.TakePhotoAsync));
            PickPhotoCommand = new RelayCommand(() => _ = AttachPhotoAsync(_photoService.PickFromGalleryAsync));
            RemovePhotoCommand = new RelayCommand(() => _ = RemovePhotoAsync());
            ToggleReminderCommand = new RelayCommand(() => _ = ToggleReminderAsync());
            ToggleDoneCommand = new RelayCommand(() => _ = ToggleDoneAsync());


            GoBackCommand = new RelayCommand(() => _ = _navigation.GoToAsync(Routes.Back));
            EditCommand = new RelayCommand(() => _ = _navigation.GoToAsync(
                Routes.AddCourse,
                new Dictionary<string, object> { { QueryKeys.EditCourse, Course } }));
            DeleteCommand = new RelayCommand(() => IsConfirmingDelete = true);

            ConfirmDeleteCommand = new RelayCommand(() =>
            {
                IsConfirmingDelete = false;
                _ = DeleteAsync();
            });
            CancelDeleteCommand = new RelayCommand(() => IsConfirmingDelete = false);
        }

        /// <summary>Shell calls this when the page opens. Grabs the course it was handed and lists its assignments.</summary>
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue(QueryKeys.Course, out object? value) && value is Course course)
            {
                Course = course;
                _openedByAccountId = _authService.AccountId;
                ShowAssignments();
            }
        }

        // whose course this is. see HideIfSomebodyElseSignedIn
        private Guid? _openedByAccountId;

        /// <summary>Empties the page when a different person signs in while it's open, so they don't see this course.</summary>
        private void HideIfSomebodyElseSignedIn()
        {
            if (_authService.AccountId is null || _authService.AccountId == _openedByAccountId)
                return;

            IsAssignmentSheetOpen = false;
            IsConfirmingDelete = false;
            Course = new Course();
            ShowAssignments();
        }

        // /* ---------- only listen to login changes while the page is on screen ---------- */

        // the login service lives for the whole app, but this page model is made fresh
        // every time a course opens. if it never unhooks, every old page stays stuck in memory

        private bool _isListening;

        /// <summary>Starts listening for sign in / sign out. The page calls this when it shows up.</summary>
        public void Activate()
        {
            if (_isListening)
                return;

            _authService.SignInChanged += OnSignInChanged;
            _isListening = true;

            // something could have changed while the page was hidden
            HideIfSomebodyElseSignedIn();
            OnPropertyChanged(nameof(IsSignedIn));
        }

        /// <summary>Stops listening. The page calls this when it goes away, so the auth service lets go of it.</summary>
        public void Deactivate()
        {
            if (!_isListening)
                return;

            _authService.SignInChanged -= OnSignInChanged;
            _isListening = false;
        }

        /// <summary>Sign in flipped, so the grade row shows or hides.</summary>
        private void OnSignInChanged(object? sender, EventArgs eventArgs)
        {
            HideIfSomebodyElseSignedIn();
            OnPropertyChanged(nameof(IsSignedIn));
        }

        /// <summary>Fills the list from the course, soonest due first.</summary>
        private void ShowAssignments()
        {
            Assignments.Clear();
            foreach (Assignment assignment in Course.Assignments.OrderBy(assignment => assignment.DueDate))
                Assignments.Add(new AssignmentRowItem(assignment, _photoService.GetFullPath));

            OnPropertyChanged(nameof(HasAssignments));
            OnPropertyChanged(nameof(HasNoAssignments));
        }

        // /* ---------- assignment card actions ---------- */

        /// <summary>
        /// Gets a photo and attaches it to the open assignment. getPhoto is either
        /// "open the camera" or "open the gallery". Rolls back if the save fails.
        /// </summary>
        private async Task AttachPhotoAsync(Func<Task<PhotoResult>> getPhoto)
        {
            AssignmentRowItem? row = SelectedAssignment;
            if (row is null || IsSheetBusy)
                return;

            IsSheetBusy = true;
            SheetMessage = string.Empty;

            try
            {
                PhotoResult result = await getPhoto();

                // backing out isn't an error, so say nothing
                if (result.Status == PhotoStatus.Cancelled)
                    return;

                if (result.Status != PhotoStatus.Saved)
                {
                    SheetMessage = result.Message;
                    return;
                }

                string? oldPhoto = row.Assignment.PhotoFileName;
                row.Assignment.PhotoFileName = result.FileName;

                if (!await TrySaveAssignmentAsync(row))
                {
                    // the save didn't stick, so put the old photo back and
                    // clean up the new copy so it doesn't sit there forever
                    row.Assignment.PhotoFileName = oldPhoto;
                    _photoService.Delete(result.FileName);
                    return;
                }

                // the new one is saved, so the one it replaced can go
                _photoService.Delete(oldPhoto);

                row.Refresh();
                SheetMessage = result.Message;
            }
            finally
            {
                IsSheetBusy = false;
            }
        }

        /// <summary>Takes the photo off the open assignment and deletes the file once that's saved.</summary>
        private async Task RemovePhotoAsync()
        {
            AssignmentRowItem? row = SelectedAssignment;
            if (row is null || IsSheetBusy || !row.HasPhoto)
                return;

            string? oldPhoto = row.Assignment.PhotoFileName;
            row.Assignment.PhotoFileName = null;

            if (!await TrySaveAssignmentAsync(row))
            {
                // keep the photo if we couldn't save that it's gone
                row.Assignment.PhotoFileName = oldPhoto;
                return;
            }

            _photoService.Delete(oldPhoto);

            row.Refresh();
            SheetMessage = "Photo removed.";
        }

        /// <summary>Turns the open assignment's reminder on or off, keeping the phone and the saved file in step.</summary>
        private async Task ToggleReminderAsync()
        {
            AssignmentRowItem? row = SelectedAssignment;
            if (row is null || IsSheetBusy)
                return;

            IsSheetBusy = true;

            try
            {
                bool wasOn = row.Assignment.ReminderOn;
                string message;

                if (wasOn)
                {
                    // the notification gets cancelled after the save below sticks
                    row.Assignment.ReminderOn = false;
                    message = "Reminder turned off.";
                }
                else
                {
                    ReminderResult result = await _reminderService.ScheduleAsync(row.Assignment, Course.CourseCode);
                    row.Assignment.ReminderOn = result.Status == ReminderStatus.Scheduled;

                    // covers the bad cases too: notifications off, already due, not on this device
                    message = result.Message;
                }

                if (!await TrySaveAssignmentAsync(row))
                {
                    // the phone and the saved file have to agree, so undo a reminder
                    // that just got scheduled and put the switch back where it was
                    if (!wasOn && row.Assignment.ReminderOn)
                        _reminderService.Cancel(row.Assignment);

                    row.Assignment.ReminderOn = wasOn;
                    return;
                }

                if (wasOn)
                    _reminderService.Cancel(row.Assignment);

                SheetMessage = message;
                row.Refresh();
            }
            finally
            {
                IsSheetBusy = false;
            }
        }

        /// <summary>Flips the open assignment between done and not done, and drops its reminder once it's done.</summary>
        private async Task ToggleDoneAsync()
        {
            AssignmentRowItem? row = SelectedAssignment;
            if (row is null || IsSheetBusy)
                return;

            bool wasCompleted = row.Assignment.IsCompleted;
            bool wasReminderOn = row.Assignment.ReminderOn;

            row.Assignment.IsCompleted = !wasCompleted;

            // no point reminding about something that's finished
            bool dropReminder = row.Assignment.IsCompleted && wasReminderOn;
            if (dropReminder)
                row.Assignment.ReminderOn = false;

            if (!await TrySaveAssignmentAsync(row))
            {
                // nothing saved, so nothing changes. the reminder is still scheduled too
                row.Assignment.IsCompleted = wasCompleted;
                row.Assignment.ReminderOn = wasReminderOn;
                return;
            }

            // only cancel the phone notification once the save stuck
            if (dropReminder)
                _reminderService.Cancel(row.Assignment);

            row.Refresh();
            SheetMessage = row.Assignment.IsCompleted ? "Marked done. Nice." : "Marked not done.";
        }

        /// <summary>
        /// Saves one assignment to the phone (local-assignments.json).
        /// Returns false and puts a message on the card when the file can't be written,
        /// so a full phone or a locked file shows up as a message instead of a silent crash.
        /// </summary>
        private async Task<bool> TrySaveAssignmentAsync(AssignmentRowItem row)
        {
            try
            {
                await _courseRepository.UpdateAssignmentLocalAsync(Course.ID, row.Assignment);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                SheetMessage = "Couldn't save that on this phone. Try again.";
                return false;
            }
        }

        // /* ---------- deleting the course ---------- */

        /// <summary>Deletes the course (asking for a login if needed), cleans up its reminders and photos, and goes back.</summary>
        private async Task DeleteAsync()
        {
            if (IsBusy)
                return;

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                await _authService.RunWriteAsync(async () =>
                {
                    await _courseRepository.DeleteCourseAsync(Course.ID);
                    return true;
                });

                // the course is gone, so its reminders and photos go with it
                foreach (AssignmentRowItem row in Assignments)
                {
                    _reminderService.Cancel(row.Assignment);
                    _photoService.Delete(row.Assignment.PhotoFileName);
                }

                await _navigation.GoToAsync(
                    Routes.Back,
                    new Dictionary<string, object> { { QueryKeys.DeletedCourse, Course } });
            }
            catch (Exception exception) when (exception is ApiRequestException or LoginCancelledException)
            {
                ErrorMessage = exception.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
