using GritTrack.Services.Api;
using GritTrack.Services.Offline;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;

namespace GritTrack.PageModels
{
    /// <summary>
    /// The extra services the course list needs. CourseListPageModel was up to 9 constructor
    /// parameters and the code checker only likes 8 or less, so the four "side" services
    /// (login, offline sync, photos, reminders) ride together in one bag.
    /// </summary>
    public sealed class CourseListPageModelServices
    {
        /// <summary>Dependency injection fills this in, same as any other service.</summary>
        public CourseListPageModelServices(IAuthService authService, ISyncService syncService, IPhotoService photoService, IReminderService reminderService)
        {
            AuthService = authService;
            SyncService = syncService;
            PhotoService = photoService;
            ReminderService = reminderService;
        }

        /// <summary>Signing in and out.</summary>
        public IAuthService AuthService { get; }

        /// <summary>The offline waiting list and the Sync button.</summary>
        public ISyncService SyncService { get; }

        /// <summary>Camera, gallery and saved assignment photos.</summary>
        public IPhotoService PhotoService { get; }

        /// <summary>Due date reminders.</summary>
        public IReminderService ReminderService { get; }
    }
}
