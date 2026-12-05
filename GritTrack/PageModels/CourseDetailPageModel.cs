using System.Collections.ObjectModel;
using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;

namespace GritTrack.PageModels
{
    public class CourseDetailPageModel : BaseViewModel, IQueryAttributable
    {
        private readonly INavigationService _navigation;
        private readonly ICourseRepository _courseRepository;
        private readonly IAuthService _authService;
        private readonly IPhotoService _photoService;
        private readonly IReminderService _reminderService;

        private Course _course = new();
        public Course Course
        {
            get => _course;
            set => SetProperty(ref _course, value);
        }

        private bool _isConfirmingDelete;
        public bool IsConfirmingDelete
        {
            get => _isConfirmingDelete;
            set => SetProperty(ref _isConfirmingDelete, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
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

        // ---- assignments on this course ----

        public ObservableCollection<AssignmentRowItem> Assignments { get; } = new();

        public bool HasAssignments => Assignments.Count > 0;
        public bool HasNoAssignments => Assignments.Count == 0;

        // the assignment whose card is open (photo, reminder, done)
        private AssignmentRowItem? _selectedAssignment;
        public AssignmentRowItem? SelectedAssignment
        {
            get => _selectedAssignment;
            set => SetProperty(ref _selectedAssignment, value);
        }

        private bool _isAssignmentSheetOpen;
        public bool IsAssignmentSheetOpen
        {
            get => _isAssignmentSheetOpen;
            set => SetProperty(ref _isAssignmentSheetOpen, value);
        }

        // true while the camera, gallery or a save is in progress
        private bool _isSheetBusy;
        public bool IsSheetBusy
        {
            get => _isSheetBusy;
            set => SetProperty(ref _isSheetBusy, value);
        }

        // what just happened on the card, good or bad ("Photo saved.", "Camera access is off...")
        private string _sheetMessage = string.Empty;
        public string SheetMessage
        {
            get => _sheetMessage;
            set
            {
                SetProperty(ref _sheetMessage, value);
                OnPropertyChanged(nameof(HasSheetMessage));
            }
        }

        public bool HasSheetMessage => !string.IsNullOrEmpty(SheetMessage);

        public RelayCommand<AssignmentRowItem> OpenAssignmentCommand { get; }
        public RelayCommand CloseAssignmentCommand { get; }
        public RelayCommand TakePhotoCommand { get; }
        public RelayCommand PickPhotoCommand { get; }
        public RelayCommand RemovePhotoCommand { get; }
        public RelayCommand ToggleReminderCommand { get; }
        public RelayCommand ToggleDoneCommand { get; }

        /// <summary>True when someone is logged in. the grade row hides when nobody is, same as the course list.</summary>
        public bool IsSignedIn => _authService.IsSignedIn;

        public RelayCommand GoBackCommand { get; }
        public RelayCommand EditCommand { get; }

        public RelayCommand DeleteCommand { get; }
        public RelayCommand ConfirmDeleteCommand { get; }
        public RelayCommand CancelDeleteCommand { get; }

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

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue(QueryKeys.Course, out object? value) && value is Course course)
            {
                Course = course;
                ShowAssignments();
            }
        }

        // ---- only listen to login changes while the page is on screen ----
        // the auth service lives for the whole app, but this page model is made fresh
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

        private void OnSignInChanged(object? sender, EventArgs eventArgs) => OnPropertyChanged(nameof(IsSignedIn));

        private void ShowAssignments()
        {
            Assignments.Clear();
            foreach (Assignment assignment in Course.Assignments.OrderBy(assignment => assignment.DueDate))
                Assignments.Add(new AssignmentRowItem(assignment, _photoService.GetFullPath));

            OnPropertyChanged(nameof(HasAssignments));
            OnPropertyChanged(nameof(HasNoAssignments));
        }

        // getPhoto is either "open the camera" or "open the gallery"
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
