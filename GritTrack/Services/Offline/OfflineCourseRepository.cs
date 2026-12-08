using GritTrack.Models;
using GritTrack.Services.Api;

namespace GritTrack.Services.Offline
{
    /// <summary>
    /// Wraps the real API repository and adds offline mode. Sync sends the waiting list later,
    /// and everything else in the app still just sees an ICourseRepository.
    /// </summary>
    // when the server can't be reached:
    //   - loading shows the last list we got, saved on the phone
    //   - saving or deleting goes on a waiting list instead of failing
    public class OfflineCourseRepository : ICourseRepository, ISyncService
    {
        // /* ---------- setup ---------- */

        private readonly ICourseRepository _inner;
        private readonly JsonFile<List<PendingChange>> _pendingFile;
        private readonly JsonFile<List<Course>> _cacheFile;
        private readonly Func<string, double> _gradePointsFor;
        private readonly Func<int, int, Task>? _onCourseIdAssigned;
        private readonly Func<int, Task>? _onTemporaryCourseDiscarded;

        // only one load, save or sync at a time, so the waiting list never gets mixed up
        private readonly SemaphoreSlim _gate = new(1, 1);
        private List<PendingChange>? _pending;

        /// <summary>
        /// Dependency injection hands over the real repository, the two JSON files (waiting list and
        /// saved copy of the list), and a few helpers for grade points and moving assignments around.
        /// </summary>
        // gradePointsFor: letter grade -> points, because offline there's no server to work it out
        // onCourseIdAssigned: (temporary id, real id) once a course made offline reaches the server
        // onTemporaryCourseDiscarded: temporary id of a course made offline and then deleted before it ever synced,
        //   so its assignments don't hang around and land on the next offline course that reuses that id
        public OfflineCourseRepository(
            ICourseRepository inner,
            JsonFile<List<PendingChange>> pendingFile,
            JsonFile<List<Course>> cacheFile,
            Func<string, double> gradePointsFor,
            Func<int, int, Task>? onCourseIdAssigned = null,
            Func<int, Task>? onTemporaryCourseDiscarded = null)
        {
            _inner = inner;
            _pendingFile = pendingFile;
            _cacheFile = cacheFile;
            _gradePointsFor = gradePointsFor;
            _onCourseIdAssigned = onCourseIdAssigned;
            _onTemporaryCourseDiscarded = onTemporaryCourseDiscarded;
        }

        // /* ---------- sync status ---------- */

        /// <summary>True when the last call couldn't reach the server.</summary>
        public bool IsOffline { get; private set; }

        /// <summary>How many changes are still waiting on the phone.</summary>
        public int PendingCount => _pending?.Count ?? 0;

        /// <summary>One "course code: what went wrong" line for each change the server turned down.</summary>
        public IReadOnlyList<string> Problems => _pending is null
            ? Array.Empty<string>()
            : _pending.Where(change => change.Problem is not null)
                .Select(change => $"{change.Course.CourseCode}: {change.Problem}")
                .ToList();

        /// <summary>Raised after any load, save, delete or sync, so the banner can update.</summary>
        public event EventHandler? Changed;

        // /* ---------- courses ---------- */

        /// <summary>
        /// Loads from the server (and saves a copy on the phone). with no server it shows that saved copy.
        /// either way the waiting changes get laid on top.
        /// </summary>
        public async Task<List<Course>> GetCoursesAsync()
        {
            List<Course> courses;

            await _gate.WaitAsync();
            try
            {
                List<PendingChange> pending = await LoadPendingAsync();
                List<Course> serverCourses;

                try
                {
                    serverCourses = await _inner.GetCoursesAsync();
                    IsOffline = false;
                    await _cacheFile.WriteAsync(serverCourses.Select(PendingChangeRules.Copy).ToList());
                }
                catch (ApiUnreachableException)
                {
                    serverCourses = await _cacheFile.ReadAsync();
                    IsOffline = true;
                }

                courses = PendingChangeRules.ApplyTo(serverCourses, pending);

                // courses from the saved copy or the waiting list come without assignments
                foreach (Course course in courses.Where(course => course.Assignments.Count == 0))
                    course.Assignments = await _inner.GetAssignmentsLocalAsync(course.ID);
            }
            finally
            {
                _gate.Release();
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return courses;
        }

        /// <summary>Saves to the server when it can, otherwise puts the save on the waiting list.</summary>
        public async Task<Course> SaveCourseAsync(Course course)
        {
            Course saved;

            await _gate.WaitAsync();
            try
            {
                List<PendingChange> pending = await LoadPendingAsync();
                bool isNew = course.ID == 0;

                // a negative ID means the server has never seen this course, so
                // there's nothing to call: just update what's waiting
                if (course.ID < 0)
                {
                    saved = await QueueAsync(pending, PendingChangeKind.Update, course);
                }
                else
                {
                    try
                    {
                        saved = await _inner.SaveCourseAsync(course);
                        IsOffline = false;

                        // this save is newer than anything that was waiting for the same course
                        if (pending.RemoveAll(change => change.Course.ID == saved.ID) > 0)
                            await _pendingFile.WriteAsync(pending);

                        await UpdateCacheAsync(cache =>
                        {
                            cache.RemoveAll(cached => cached.ID == saved.ID);
                            cache.Add(PendingChangeRules.Copy(saved));
                        });
                    }
                    catch (ApiUnreachableException)
                    {
                        IsOffline = true;
                        saved = await QueueAsync(pending, isNew ? PendingChangeKind.Create : PendingChangeKind.Update, course);
                    }
                }
            }
            finally
            {
                _gate.Release();
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return saved;
        }

        /// <summary>Deletes on the server when it can, otherwise puts the delete on the waiting list.</summary>
        public async Task DeleteCourseAsync(int courseId)
        {
            await _gate.WaitAsync();
            try
            {
                List<PendingChange> pending = await LoadPendingAsync();

                if (courseId < 0)
                {
                    await QueueAsync(pending, PendingChangeKind.Delete, new Course { ID = courseId });

                    // this course never reached the server, so its assignments have nowhere to go.
                    // clear them now, because the next offline course can get this same negative ID
                    if (_onTemporaryCourseDiscarded is not null)
                        await _onTemporaryCourseDiscarded(courseId);
                }
                else
                {
                    try
                    {
                        await _inner.DeleteCourseAsync(courseId);
                        IsOffline = false;

                        if (pending.RemoveAll(change => change.Course.ID == courseId) > 0)
                            await _pendingFile.WriteAsync(pending);

                        await UpdateCacheAsync(cache => cache.RemoveAll(cached => cached.ID == courseId));
                    }
                    catch (ApiUnreachableException)
                    {
                        IsOffline = true;

                        Course? cached = (await _cacheFile.ReadAsync()).FirstOrDefault(course => course.ID == courseId);
                        await QueueAsync(pending, PendingChangeKind.Delete, cached ?? new Course { ID = courseId });
                    }
                }
            }
            finally
            {
                _gate.Release();
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        // /* ---------- assignments ---------- */

        // assignments already live on the phone, so these go straight through

        /// <summary>Passes straight through to the real repository.</summary>
        public Task<List<Assignment>> GetAssignmentsLocalAsync(int courseId)
            => _inner.GetAssignmentsLocalAsync(courseId);

        /// <summary>Passes straight through to the real repository.</summary>
        public Task<AssignmentImportResult> SaveAssignmentsLocalAsync(int courseId, IEnumerable<Assignment> assignments)
            => _inner.SaveAssignmentsLocalAsync(courseId, assignments);

        /// <summary>Passes straight through to the real repository.</summary>
        public Task UpdateAssignmentLocalAsync(int courseId, Assignment assignment)
            => _inner.UpdateAssignmentLocalAsync(courseId, assignment);

        // /* ---------- syncing ---------- */

        /// <summary>Sends the waiting changes oldest first, and stops as soon as the server can't be reached.</summary>
        public async Task<SyncResult> SyncAsync()
        {
            int sentCount = 0;
            int problemCount = 0;
            int waitingCount = 0;
            bool stillOffline = false;

            await _gate.WaitAsync();
            try
            {
                List<PendingChange> pending = await LoadPendingAsync();

                // go through a copy, because changes come off the real list as they go through
                foreach (PendingChange change in pending.ToList())
                {
                    SendResult sendResult = await TrySendAsync(change);
                    SendOutcome outcome = sendResult.Outcome;

                    if (outcome == SendOutcome.Sent)
                        sentCount++;

                    if (outcome is SendOutcome.Sent or SendOutcome.AlreadyGone)
                    {
                        // fix the saved copy first. if the refresh after this can't reach the server,
                        // the list falls back to this copy, and it must not show the old data
                        await ApplyToCacheAsync(change, sendResult.ServerCourse);
                        pending.Remove(change);
                    }

                    // save after every change, so a sync that stops halfway never sends one twice
                    await _pendingFile.WriteAsync(pending);

                    if (outcome == SendOutcome.ServerUnreachable)
                    {
                        // still no server. stop here, the rest keeps waiting
                        stillOffline = true;
                        break;
                    }
                }

                IsOffline = stillOffline;
                problemCount = pending.Count(change => change.Problem is not null);
                waitingCount = pending.Count - problemCount;
            }
            finally
            {
                _gate.Release();
                Changed?.Invoke(this, EventArgs.Empty);
            }

            return new SyncResult(sentCount, problemCount, waitingCount, stillOffline);
        }

        /// <summary>Throws away the changes the server turned down and says how many.</summary>
        public async Task<int> DiscardProblemsAsync()
        {
            int removed;

            await _gate.WaitAsync();
            try
            {
                List<PendingChange> pending = await LoadPendingAsync();
                removed = pending.RemoveAll(change => change.Problem is not null);
                if (removed > 0)
                    await _pendingFile.WriteAsync(pending);
            }
            finally
            {
                _gate.Release();
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return removed;
        }

        // /* ---------- sending one change ---------- */

        /// <summary>How sending one waiting change went.</summary>
        private enum SendOutcome
        {
            Sent,
            AlreadyGone,       // 404: the course isn't on the server anymore, nothing to do
            TurnedDown,        // the server said no (duplicate code, bad field...)
            ServerUnreachable
        }

        /// <summary>
        /// What came back from trying to send one change: how it went, plus the course
        /// the server answered with (only for a create or an update that went through).
        /// </summary>
        private readonly record struct SendResult(SendOutcome Outcome, Course? ServerCourse = null);

        /// <summary>
        /// Sends one change and says how it went. a "no" from the server is
        /// written on the change so the user can see why.
        /// </summary>
        private async Task<SendResult> TrySendAsync(PendingChange change)
        {
            try
            {
                Course? serverCourse = await SendAsync(change);
                return new SendResult(SendOutcome.Sent, serverCourse);
            }
            catch (ApiUnreachableException)
            {
                return new SendResult(SendOutcome.ServerUnreachable);
            }
            catch (ApiNotFoundException)
            {
                return new SendResult(SendOutcome.AlreadyGone);
            }
            catch (ApiRequestException exception)
            {
                change.Problem = exception.Message;
                return new SendResult(SendOutcome.TurnedDown);
            }
        }

        /// <summary>Makes the actual API call for one change. gives back the server's course for a create or update.</summary>
        private async Task<Course?> SendAsync(PendingChange change)
        {
            switch (change.Kind)
            {
                case PendingChangeKind.Create:
                    int temporaryId = change.Course.ID;
                    Course toCreate = PendingChangeRules.Copy(change.Course);
                    toCreate.ID = 0; // 0 tells the API "this one is new"

                    Course created = await _inner.SaveCourseAsync(toCreate);

                    // move anything saved under the temporary ID (assignments) to the real one
                    if (_onCourseIdAssigned is not null)
                        await _onCourseIdAssigned(temporaryId, created.ID);

                    return created;

                case PendingChangeKind.Update:
                    return await _inner.SaveCourseAsync(PendingChangeRules.Copy(change.Course));

                case PendingChangeKind.Delete:
                    await _inner.DeleteCourseAsync(change.Course.ID);
                    return null;

                // a new kind got added to the enum but nobody taught the sync about it.
                // shout now instead of quietly skipping the change and losing it
                default:
                    throw new InvalidOperationException($"Unhandled PendingChangeKind: {change.Kind}");
            }
        }

        // /* ---------- saved copy and waiting list ---------- */

        /// <summary>Mirrors one change that's done (or already gone on the server) into the saved copy of the list.</summary>
        private Task ApplyToCacheAsync(PendingChange change, Course? serverCourse)
        {
            return UpdateCacheAsync(cache =>
            {
                // the temporary ID of a create never lives in the cache, and the server's answer has the real one
                cache.RemoveAll(cached => cached.ID == change.Course.ID);

                // a delete leaves the course out. an update that got a 404 has no server course either
                if (serverCourse is not null)
                {
                    cache.RemoveAll(cached => cached.ID == serverCourse.ID);
                    cache.Add(PendingChangeRules.Copy(serverCourse));
                }
            });
        }

        /// <summary>Puts a change on the waiting list and hands back the course marked as waiting to sync.</summary>
        private async Task<Course> QueueAsync(List<PendingChange> pending, PendingChangeKind kind, Course course)
        {
            Course snapshot = PendingChangeRules.Copy(course);
            snapshot.GradePoints = _gradePointsFor(snapshot.CurrentGrade);

            Course queued = PendingChangeRules.Add(pending, kind, snapshot);
            await _pendingFile.WriteAsync(pending);

            Course result = PendingChangeRules.Copy(queued);
            result.IsPendingSync = true;

            // the edit form sends a course with no assignments on it, so put them back
            result.Assignments = course.Assignments.Count > 0
                ? course.Assignments
                : await _inner.GetAssignmentsLocalAsync(queued.ID);
            return result;
        }

        /// <summary>Reads the saved copy of the list, lets the caller change it, then writes it back.</summary>
        private async Task UpdateCacheAsync(Action<List<Course>> change)
        {
            List<Course> cache = await _cacheFile.ReadAsync();
            change(cache);
            await _cacheFile.WriteAsync(cache);
        }

        /// <summary>Reads the waiting list from its file the first time, then keeps it in memory.</summary>
        private async Task<List<PendingChange>> LoadPendingAsync()
            => _pending ??= await _pendingFile.ReadAsync();
    }
}
