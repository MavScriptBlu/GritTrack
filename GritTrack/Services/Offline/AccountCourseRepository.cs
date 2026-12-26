using GritTrack.Models;
using GritTrack.Services.Api;

namespace GritTrack.Services.Offline
{
    /// <summary>
    /// Keeps everybody's courses apart on a shared phone. each account gets its own folder, its own saved copy,
    /// its own waiting list and its own assignments, and every call goes to whoever is signed in right now.
    /// the rest of the app still just sees an ICourseRepository.
    /// </summary>
    public class AccountCourseRepository : ICourseRepository, ISyncService
    {
        // /* ---------- setup ---------- */

        private const string AccountsFolderName = "accounts";
        private const string NoAccountFolderName = "no-account";
        private const string PendingFileName = "pending-changes.json";
        private const string CacheFileName = "courses-cache.json";

        private readonly IAuthService _authService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly GpaCalculatorService _gpaCalculator;

        // one set per account, kept so a slow call finishes in the folder it started in.
        // Guid.Empty stands for "nobody signed in"
        private readonly Dictionary<Guid, AccountStorage> _storages = new();
        private readonly object _storagesLock = new();

        /// <summary>One account's courses. Offline is null when nobody is signed in.</summary>
        private sealed record AccountStorage(ICourseRepository Courses, OfflineCourseRepository? Offline);

        /// <summary>Dependency injection hands over the login, the API clients and the GPA math.</summary>
        public AccountCourseRepository(IAuthService authService, IHttpClientFactory httpClientFactory, GpaCalculatorService gpaCalculator)
        {
            _authService = authService;
            _httpClientFactory = httpClientFactory;
            _gpaCalculator = gpaCalculator;

            // a different person means a different waiting list, so the sync card has to look again
            _authService.SignInChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        }

        // /* ---------- picking the right account ---------- */

        /// <summary>The storage for whoever is signed in right now, made the first time it's needed.</summary>
        private AccountStorage Current
        {
            get
            {
                Guid? accountId = _authService.AccountId;

                lock (_storagesLock)
                {
                    if (!_storages.TryGetValue(accountId ?? Guid.Empty, out AccountStorage? storage))
                    {
                        storage = accountId is null ? CreateNoAccountStorage() : CreateAccountStorage(accountId.Value);
                        _storages[accountId ?? Guid.Empty] = storage;
                    }

                    return storage;
                }
            }
        }

        /// <summary>
        /// Nobody signed in: straight to the API with no offline mode. saving a change here with
        /// no name on it would leave it stranded, since signing in switches to a different waiting list.
        /// </summary>
        private AccountStorage CreateNoAccountStorage()
        {
            LocalAssignmentStore assignmentStore = new LocalAssignmentStore(CreateFolder(NoAccountFolderName));
            return new AccountStorage(CreateApiRepository(assignmentStore, accountId: null), Offline: null);
        }

        /// <summary>One account's own folder with the whole offline setup inside.</summary>
        private AccountStorage CreateAccountStorage(Guid accountId)
        {
            string folder = CreateFolder(accountId.ToString());
            ClaimOldFiles(folder);

            LocalAssignmentStore assignmentStore = new LocalAssignmentStore(folder);
            OfflineCourseRepository offline = new OfflineCourseRepository(
                CreateApiRepository(assignmentStore, accountId),
                new JsonFile<List<PendingChange>>(Path.Combine(folder, PendingFileName)),
                new JsonFile<List<Course>>(Path.Combine(folder, CacheFileName)),
                _gpaCalculator.GetGradePoints,
                assignmentStore.MoveCourseAsync,
                assignmentStore.RemoveCourseAsync);

            // only pass it on while this account is still the one on screen
            offline.Changed += (_, _) =>
            {
                if (_authService.AccountId == accountId)
                    Changed?.Invoke(this, EventArgs.Empty);
            };

            return new AccountStorage(offline, offline);
        }

        /// <summary>The repository that really talks to the API, tagged with whose courses it's for.</summary>
        private ApiCourseRepository CreateApiRepository(LocalAssignmentStore assignmentStore, Guid? accountId)
            => new(_httpClientFactory.CreateClient(ApiCourseRepository.HttpClientName), assignmentStore, accountId);

        /// <summary>Makes (or finds) a folder under "accounts" in the app's own storage.</summary>
        private static string CreateFolder(string name)
            => Directory.CreateDirectory(Path.Combine(FileSystem.AppDataDirectory, AccountsFolderName, name)).FullName;

        /// <summary>
        /// Files from before accounts existed sit loose in the app's folder. the first person to
        /// sign in on this phone gets them, and since they get moved, nobody after that does.
        /// </summary>
        private static void ClaimOldFiles(string folder)
        {
            foreach (string fileName in new[] { PendingFileName, CacheFileName, LocalAssignmentStore.FileName })
            {
                string oldPath = Path.Combine(FileSystem.AppDataDirectory, fileName);
                string newPath = Path.Combine(folder, fileName);

                try
                {
                    if (File.Exists(oldPath) && !File.Exists(newPath))
                        File.Move(oldPath, newPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // couldn't move it. leave it where it is instead of losing it
                }
            }
        }

        // /* ---------- courses and assignments ---------- */

        /// <summary>Loads the signed in account's courses.</summary>
        public Task<List<Course>> GetCoursesAsync() => Current.Courses.GetCoursesAsync();

        /// <summary>Saves a course to the signed in account.</summary>
        public Task<Course> SaveCourseAsync(Course course) => Current.Courses.SaveCourseAsync(course);

        /// <summary>Deletes one of the signed in account's courses.</summary>
        public Task DeleteCourseAsync(int courseId) => Current.Courses.DeleteCourseAsync(courseId);

        /// <summary>Reads one course's assignments from this account's file.</summary>
        public Task<List<Assignment>> GetAssignmentsLocalAsync(int courseId) => Current.Courses.GetAssignmentsLocalAsync(courseId);

        /// <summary>Adds assignments to this account's file.</summary>
        public Task<AssignmentImportResult> SaveAssignmentsLocalAsync(int courseId, IEnumerable<Assignment> assignments)
            => Current.Courses.SaveAssignmentsLocalAsync(courseId, assignments);

        /// <summary>Saves changes to one assignment in this account's file.</summary>
        public Task UpdateAssignmentLocalAsync(int courseId, Assignment assignment)
            => Current.Courses.UpdateAssignmentLocalAsync(courseId, assignment);

        // /* ---------- offline mode ---------- */

        /// <inheritdoc />
        public event EventHandler? Changed;

        /// <inheritdoc />
        public bool IsOffline => Current.Offline?.IsOffline ?? false;

        /// <inheritdoc />
        public int PendingCount => Current.Offline?.PendingCount ?? 0;

        /// <inheritdoc />
        public IReadOnlyList<string> Problems => Current.Offline?.Problems ?? Array.Empty<string>();

        /// <summary>Sends this account's waiting changes. Nobody signed in = ask for a login first.</summary>
        public async Task<SyncResult> SyncAsync()
        {
            OfflineCourseRepository offline = Current.Offline ?? throw new AuthenticationRequiredException();
            return await offline.SyncAsync();
        }

        /// <summary>Throws away the changes the server turned down for this account.</summary>
        public Task<int> DiscardProblemsAsync() => Current.Offline?.DiscardProblemsAsync() ?? Task.FromResult(0);
    }
}
