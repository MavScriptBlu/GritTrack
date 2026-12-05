using GritTrack.Models;

namespace GritTrack.Services.Reminders
{
    /// <summary>How a try at setting a reminder turned out.</summary>
    public enum ReminderStatus
    {
        Scheduled,
        PermissionDenied, // notifications are turned off for the app
        NotAvailable,     // this kind of device can't do reminders
        TooLate,          // it's already due (or done)
        Failed
    }

    /// <summary>What happened, plus a message that's safe to show on screen.</summary>
    public record ReminderResult(ReminderStatus Status, string Message);

    /// <summary>Sets and cancels the "it's due soon" notification for an assignment.</summary>
    public interface IReminderService
    {
        /// <summary>Sets the due-soon reminder for this assignment and says how it went.</summary>
        Task<ReminderResult> ScheduleAsync(Assignment assignment, string courseCode);

        /// <summary>Takes back the reminder for this assignment, if there is one.</summary>
        void Cancel(Assignment assignment);
    }
}
