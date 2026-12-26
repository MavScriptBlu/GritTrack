using System.Text.Json;
using GritTrack.Models;

namespace GritTrack.Services
{
    /// <summary>
    /// Keeps assignments in a JSON file on the phone until the API can store them.
    /// one course ID maps to that course's list of assignments.
    /// </summary>
    public class LocalAssignmentStore
    {
        // /* ---------- setup ---------- */

        // only one read or write at a time, so two saves can't step on each other
        private readonly SemaphoreSlim _gate = new(1, 1);
        private Dictionary<int, List<Assignment>>? _assignmentsByCourseId;

        /// <summary>The assignments file's name.</summary>
        public const string FileName = "local-assignments.json";

        private readonly string _filePath;

        /// <summary>Takes the folder to keep the file in. each account gets its own (see AccountCourseRepository).</summary>
        public LocalAssignmentStore(string folder)
        {
            _filePath = Path.Combine(folder, FileName);
        }

        // /* ---------- reading ---------- */

        /// <summary>One course's assignments (an empty list if it has none yet).</summary>
        public async Task<List<Assignment>> GetAsync(int courseId)
        {
            await _gate.WaitAsync();
            try
            {
                Dictionary<int, List<Assignment>> all = await LoadAsync();
                if (!all.TryGetValue(courseId, out List<Assignment>? assignments))
                    return new List<Assignment>();

                foreach (Assignment assignment in assignments)
                    assignment.CourseID = courseId;

                return assignments.ToList();
            }
            finally
            {
                _gate.Release();
            }
        }

        // /* ---------- saving ---------- */

        /// <summary>Adds assignments to a course, skipping duplicates (see AssignmentDuplicateRule).</summary>
        public async Task<AssignmentImportResult> AddAsync(int courseId, IEnumerable<Assignment> assignments)
        {
            await _gate.WaitAsync();
            try
            {
                Dictionary<int, List<Assignment>> all = await LoadAsync();
                if (!all.TryGetValue(courseId, out List<Assignment>? existing))
                {
                    existing = new List<Assignment>();
                    all[courseId] = existing;
                }

                AssignmentImportResult result = AssignmentDuplicateRule.Filter(existing, assignments);

                if (result.AddedCount > 0)
                {
                    existing.AddRange(result.AddedAssignments);
                    await WriteAsync(all);
                }

                return result;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Saves changes to one assignment (photo, reminder, done or not).</summary>
        public async Task UpdateAsync(int courseId, Assignment assignment)
        {
            await _gate.WaitAsync();
            try
            {
                Dictionary<int, List<Assignment>> all = await LoadAsync();
                if (!all.TryGetValue(courseId, out List<Assignment>? existing))
                    return;

                int index = existing.FindIndex(stored => stored.ID == assignment.ID);
                if (index < 0)
                    return;

                existing[index] = assignment;
                await WriteAsync(all);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// A course made offline gets a real ID when it syncs. this moves its
        /// assignments from the temporary ID to the real one.
        /// </summary>
        public async Task MoveCourseAsync(int fromCourseId, int toCourseId)
        {
            await _gate.WaitAsync();
            try
            {
                Dictionary<int, List<Assignment>> all = await LoadAsync();
                if (!all.Remove(fromCourseId, out List<Assignment>? assignments))
                    return;

                all[toCourseId] = assignments;
                await WriteAsync(all);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Drops every assignment for a course that got deleted.</summary>
        public async Task RemoveCourseAsync(int courseId)
        {
            await _gate.WaitAsync();
            try
            {
                Dictionary<int, List<Assignment>> all = await LoadAsync();
                if (all.Remove(courseId))
                    await WriteAsync(all);
            }
            finally
            {
                _gate.Release();
            }
        }

        // /* ---------- the file ---------- */

        /// <summary>Reads the file once and keeps it in memory after that. a missing or broken file starts empty.</summary>
        private async Task<Dictionary<int, List<Assignment>>> LoadAsync()
        {
            if (_assignmentsByCourseId is not null)
                return _assignmentsByCourseId;

            try
            {
                if (File.Exists(_filePath))
                {
                    string json = await File.ReadAllTextAsync(_filePath);
                    _assignmentsByCourseId = JsonSerializer.Deserialize<Dictionary<int, List<Assignment>>>(json);
                }
            }
            catch (Exception exception) when (exception is IOException or JsonException)
            {
                _assignmentsByCourseId = null;
            }

            return _assignmentsByCourseId ??= new Dictionary<int, List<Assignment>>();
        }

        /// <summary>Writes every course's assignments back to the file.</summary>
        private async Task WriteAsync(Dictionary<int, List<Assignment>> all)
        {
            string json = JsonSerializer.Serialize(all);
            await File.WriteAllTextAsync(_filePath, json);
        }
    }
}
