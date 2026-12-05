using GritTrack.Models;

namespace GritTrack.Services.Reminders
{
    /// <summary>
    /// Used on devices where the notification library doesn't work (Windows).
    /// the button still answers, it just says why nothing was set.
    /// </summary>
    public class NoReminderService : IReminderService
    {
        /// <summary>Never schedules anything, just hands back a friendly "not on this device" message.</summary>
        public Task<ReminderResult> ScheduleAsync(Assignment assignment, string courseCode)
            => Task.FromResult(new ReminderResult(ReminderStatus.NotAvailable, "Reminders only work on the phone app. This device can't show them."));

        /// <summary>Does nothing on purpose, there's never a reminder here to cancel.</summary>
        public void Cancel(Assignment assignment)
        {
            // nothing to cancel: this device never schedules a reminder in the first place
        }
    }
}
