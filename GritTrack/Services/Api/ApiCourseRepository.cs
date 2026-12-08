using System.Net.Http.Json;
using GritTrack.Models;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// The course repository that talks to the GritTrack API for courses.
    /// assignments stay on the phone in LocalAssignmentStore until the API can hold them.
    /// </summary>
    public class ApiCourseRepository : ICourseRepository
    {
        // /* ---------- setup ---------- */

        private readonly HttpClient _client;

        private readonly LocalAssignmentStore _assignmentStore;

        /// <summary>Dependency injection hands over the HttpClient for the API and the on-phone assignment store.</summary>
        public ApiCourseRepository(HttpClient client, LocalAssignmentStore assignmentStore)
        {
            _client = client;
            _assignmentStore = assignmentStore;
        }

        // /* ---------- courses (API) ---------- */

        /// <summary>Pulls every course from the API, then hangs each one's saved assignments on it.</summary>
        public async Task<List<Course>> GetCoursesAsync()
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "api/courses");
            using HttpResponseMessage response = await ApiResponseReader.SendAsync(_client, request);
            await ApiResponseReader.EnsureSuccessAsync(response);

            List<CourseResponse>? courses = await response.Content.ReadFromJsonAsync<List<CourseResponse>>(ApiResponseReader.JsonOptions);
            List<Course> loadedCourses = courses?.Select(course => course.ToCourse()).ToList() ?? new List<Course>();

            foreach (Course loadedCourse in loadedCourses)
                loadedCourse.Assignments = await _assignmentStore.GetAsync(loadedCourse.ID);

            return loadedCourses;
        }

        /// <summary>POSTs a new course (ID 0) or PUTs an edit, and hands back what the server saved.</summary>
        public async Task<Course> SaveCourseAsync(Course course)
        {
            bool isNew = course.ID == 0;

            using HttpRequestMessage request = new HttpRequestMessage(
                isNew ? HttpMethod.Post : HttpMethod.Put,
                isNew ? "api/courses" : $"api/courses/{course.ID}")
            {
                Content = JsonContent.Create(CourseRequest.From(course), options: ApiResponseReader.JsonOptions)
            };

            using HttpResponseMessage response = await ApiResponseReader.SendAsync(_client, request);
            await ApiResponseReader.EnsureSuccessAsync(response);

            CourseResponse? saved = await response.Content.ReadFromJsonAsync<CourseResponse>(ApiResponseReader.JsonOptions);
            Course savedCourse = saved?.ToCourse() ?? throw new ApiRequestException("The server answered, but not with the saved course. Try again.");

            savedCourse.Assignments = await _assignmentStore.GetAsync(savedCourse.ID);
            return savedCourse;
        }

        /// <summary>Deletes the course on the server, then clears out its assignments on the phone.</summary>
        public async Task DeleteCourseAsync(int courseId)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Delete, $"api/courses/{courseId}");
            using HttpResponseMessage response = await ApiResponseReader.SendAsync(_client, request);
            await ApiResponseReader.EnsureSuccessAsync(response);

            await _assignmentStore.RemoveCourseAsync(courseId);
        }

        // /* ---------- assignments (on the phone) ---------- */

        /// <summary>Reads one course's assignments from the phone.</summary>
        public Task<List<Assignment>> GetAssignmentsLocalAsync(int courseId)
        {
            return _assignmentStore.GetAsync(courseId);
        }

        /// <summary>Saves changes to one assignment on the phone.</summary>
        public Task UpdateAssignmentLocalAsync(int courseId, Assignment assignment)
        {
            return _assignmentStore.UpdateAsync(courseId, assignment);
        }

        /// <summary>Stamps the course ID on each assignment and adds the new ones on the phone.</summary>
        public async Task<AssignmentImportResult> SaveAssignmentsLocalAsync(int courseId, IEnumerable<Assignment> assignments)
        {
            List<Assignment> assignmentList = assignments.ToList();
            foreach (Assignment assignment in assignmentList)
                assignment.CourseID = courseId;

            // TODO: Swap to batch POST /api/courses/{courseId}/assignments once backend endpoint is live
            return await _assignmentStore.AddAsync(courseId, assignmentList);
        }
    }
}
