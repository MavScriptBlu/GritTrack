using GritTrack.Models;

namespace GritTrack.Services
{
    /// <summary>
    /// Reads and writes course data without caring where it lives. Today that's the
    /// API (ApiCourseRepository) with offline mode wrapped around it (OfflineCourseRepository).
    /// Swapping in different storage later just means a new class using this interface.
    /// </summary>
    public interface ICourseRepository
    {
        /// <summary>Loads every course.</summary>
        Task<List<Course>> GetCoursesAsync();

        /// <summary>
        /// Adds a new course (ID 0), or updates one if the ID already exists.
        /// gives back the course as stored, because the backend picks the real ID.
        /// </summary>
        Task<Course> SaveCourseAsync(Course course);

        /// <summary>Deletes the course with this ID.</summary>
        Task DeleteCourseAsync(int courseId);

        /// <summary>
        /// Assignments for one course. the API can't store these yet, so the
        /// real repository keeps them on the phone (see LocalAssignmentStore).
        /// </summary>
        Task<List<Assignment>> GetAssignmentsLocalAsync(int courseId);

        /// <summary>
        /// Adds assignments to a course and stamps CourseID on each one. skips ones
        /// the course already has (same title + due day), and says how many.
        /// </summary>
        Task<AssignmentImportResult> SaveAssignmentsLocalAsync(int courseId, IEnumerable<Assignment> assignments);

        /// <summary>
        /// Saves changes to one assignment that's already on a course
        /// (photo, reminder, done or not). matched by the assignment's ID.
        /// </summary>
        Task UpdateAssignmentLocalAsync(int courseId, Assignment assignment);
    }
}
