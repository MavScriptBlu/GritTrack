using GritTrack.Models;

namespace GritTrack.Services.Reminders
{
    /// <summary>
    /// Decides WHEN a reminder goes off and what it says. no phone stuff in
    /// here, so it's easy to test.
    /// </summary>
    public static class ReminderPlanner
    {
        /// <summary>Reminders go off at 9 in the morning.</summary>
        public const int ReminderHour = 9;

        /// <summary>
        /// 9 AM the day before it's due. if that already passed, 9 AM on the due day.
        /// if that passed too (or it's done), there's nothing to remind about, so null.
        /// </summary>
        public static DateTime? GetReminderTime(Assignment assignment, DateTime now)
        {
            if (assignment.IsCompleted)
                return null;

            DateTime dayBefore = assignment.DueDate.Date.AddDays(-1).AddHours(ReminderHour);
            if (dayBefore > now)
                return dayBefore;

            DateTime dueDay = assignment.DueDate.Date.AddHours(ReminderHour);
            return dueDay > now ? dueDay : null;
        }

        /// <summary>The notification's headline: "Due today" or "Due tomorrow" plus the assignment name.</summary>
        public static string GetTitle(Assignment assignment, DateTime remindAt)
            => remindAt.Date == assignment.DueDate.Date
                ? $"Due today: {assignment.Title}"
                : $"Due tomorrow: {assignment.Title}";

        /// <summary>The notification's body: the course, the due date and a little pep talk.</summary>
        public static string GetMessage(Assignment assignment, string courseCode)
        {
            string course = string.IsNullOrWhiteSpace(courseCode) ? "Your assignment" : courseCode;
            return $"{course} is due {assignment.DueDate:ddd, MMM d}. You got this.";
        }
    }
}
