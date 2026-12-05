using GritTrack.Models;

namespace GritTrack.Services.Offline
{
    /// <summary>
    /// The rules for the waiting list. kept apart from files and the network
    /// so they're easy to test.
    /// </summary>
    public static class PendingChangeRules
    {
        // /* ---------- adding to the list ---------- */

        /// <summary>
        /// Adds a change, keeping at most ONE entry per course. gives back the course
        /// as queued (a new one gets its temporary negative ID here).
        /// </summary>
        //   - edit a course that's still waiting to be created -> the create just gets the new details
        //   - edit twice -> only the last edit is kept
        //   - delete a course that never reached the server -> it just disappears from the list
        public static Course Add(List<PendingChange> queue, PendingChangeKind kind, Course course)
        {
            if (kind == PendingChangeKind.Create)
            {
                course.ID = NextTemporaryId(queue);
                queue.Add(new PendingChange { Kind = PendingChangeKind.Create, Course = course });
                return course;
            }

            PendingChange? existing = queue.FirstOrDefault(change => change.Course.ID == course.ID);

            if (kind == PendingChangeKind.Delete)
            {
                if (existing is not null)
                    queue.Remove(existing);

                // a course that only ever lived on this phone has nothing to delete on the server
                if (existing?.Kind != PendingChangeKind.Create)
                    queue.Add(new PendingChange { Kind = PendingChangeKind.Delete, Course = course });

                return course;
            }

            if (existing is null)
            {
                queue.Add(new PendingChange { Kind = PendingChangeKind.Update, Course = course });
            }
            else
            {
                // keep the kind (a Create stays a Create), swap in the new details
                existing.Course = course;
                existing.Problem = null;
            }

            return course;
        }

        // /* ---------- showing the list ---------- */

        /// <summary>
        /// What the list should show: the server's courses with the waiting
        /// changes laid on top, so nothing the user did offline goes missing.
        /// </summary>
        public static List<Course> ApplyTo(IEnumerable<Course> serverCourses, IReadOnlyList<PendingChange> queue)
        {
            List<Course> courses = serverCourses.ToList();

            foreach (PendingChange change in queue)
            {
                int index = courses.FindIndex(course => course.ID == change.Course.ID);

                if (change.Kind == PendingChangeKind.Delete)
                {
                    if (index >= 0)
                        courses.RemoveAt(index);
                    continue;
                }

                Course waiting = Copy(change.Course);
                waiting.IsPendingSync = true;

                if (index >= 0)
                    courses[index] = waiting;
                else
                    courses.Add(waiting);
            }

            return courses;
        }

        // /* ---------- helpers ---------- */

        /// <summary>A copy with no assignments (those are stored separately).</summary>
        public static Course Copy(Course course) => new()
        {
            ID = course.ID,
            Name = course.Name,
            CourseCode = course.CourseCode,
            Instructor = course.Instructor,
            Credits = course.Credits,
            CurrentGrade = course.CurrentGrade,
            GradePoints = course.GradePoints
        };

        /// <summary>-1, then -2, and so on. real IDs from the server are always above 0, so these can't clash.</summary>
        private static int NextTemporaryId(List<PendingChange> queue)
        {
            int lowest = queue.Count == 0 ? 0 : Math.Min(0, queue.Min(change => change.Course.ID));
            return lowest - 1;
        }
    }
}
