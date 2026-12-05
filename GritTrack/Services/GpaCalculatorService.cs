using GritTrack.Models;

namespace GritTrack.Services
{
    /// <summary>
    /// How close the GPA is to the PTK lines. Drives the theme color and the status pill.
    /// </summary>
    public enum GpaStatus
    {
        Safe,
        Watch,
        AtRisk
    }

    /// <summary>
    /// All the GPA math in one spot: letter grades to points, percents to letters,
    /// credit weighted GPA, and where that GPA sits next to the PTK lines.
    /// No state of its own, so any page can share it.
    /// </summary>
    public class GpaCalculatorService
    {
        // /* ---------- PTK lines ---------- */

        /// <summary>The GPA PTK wants before they invite you in.</summary>
        public const double PtkInitiationGpa = 3.5;

        /// <summary>The GPA you have to stay at or above to stay a member in good standing.</summary>
        public const double PtkGoodStandingGpa = 3.0;

        // /* ---------- grade scale ---------- */

        // the 4.0 scale. lookups are by the trimmed, upper case letter so "b+ " still works
        private static readonly Dictionary<string, double> GradeTable = new()
        {
            { "A",  4.0 }, { "A-", 3.7 },
            { "B+", 3.3 }, { "B",  3.0 }, { "B-", 2.7 },
            { "C+", 2.3 }, { "C",  2.0 }, { "C-", 1.7 },
            { "D+", 1.3 }, { "D",  1.0 }, { "D-", 0.7 },
            { "F",  0.0 }
        };

        /// <summary>Turns a letter grade like "A-" into grade points like 3.7. Blank or unknown = 0.</summary>
        public double GetGradePoints(string letterGrade)
        {
            if (string.IsNullOrWhiteSpace(letterGrade))
                return 0.0;

            return GradeTable.TryGetValue(letterGrade.Trim().ToUpperInvariant(), out double points)
                ? points
                : 0.0;
        }

        /// <summary>Turns a percent into the letter grade it lands on (93 and up is an A, and so on).</summary>
        public string GetLetterGradeFromPercent(double percent) => percent switch
        {
            >= 93 => "A",
            >= 90 => "A-",
            >= 87 => "B+",
            >= 83 => "B",
            >= 80 => "B-",
            >= 77 => "C+",
            >= 73 => "C",
            >= 70 => "C-",
            >= 67 => "D+",
            >= 63 => "D",
            >= 60 => "D-",
            _ => "F"
        };

        // /* ---------- course percent ---------- */

        /// <summary>
        /// The percent a course sits at from its graded assignments.
        /// Null when nothing has a score yet, so the page can say "no grade yet" instead of 0%.
        /// </summary>
        public double? GetCoursePercent(Course course)
        {
            // one trip through the list adds up both totals, no extra lists made along the way
            double pointsEarned = 0.0;
            double pointsPossible = 0.0;
            int gradedCount = 0;

            foreach (Assignment assignment in course.Assignments)
            {
                if (assignment.PointsEarned.HasValue && assignment.PointsPossible > 0)
                {
                    pointsEarned += assignment.PointsEarned.Value;
                    pointsPossible += assignment.PointsPossible;
                    gradedCount++;
                }
            }

            // points only ever add up from positive numbers, so "nothing" means 0 or less
            if (gradedCount == 0 || pointsPossible <= 0)
                return null;

            return (pointsEarned / pointsPossible) * 100.0;
        }

        // /* ---------- GPA ---------- */

        /// <summary>GPA across all courses. Bigger classes count for more, same as a real transcript.</summary>
        public double CalculateGpa(IEnumerable<Course> courses) => CalculateGpa(courses, startingGpa: 0, startingCredits: 0);

        /// <summary>Same as above, but also blends in a starting GPA from before this app (past semesters, transfer credits).</summary>
        public double CalculateGpa(IEnumerable<Course> courses, double startingGpa, double startingCredits)
        {
            // one trip through the list, adding up points times credits as it goes
            double totalPoints = 0.0;
            double totalCredits = 0.0;

            foreach (Course course in courses)
            {
                // a 0 credit course (like an orientation) shouldn't pull the GPA anywhere
                if (course.Credits > 0)
                {
                    totalPoints += course.GradePoints * course.Credits;
                    totalCredits += course.Credits;
                }
            }

            // only blend it in if there's an actual credit count behind it
            if (startingCredits > 0)
            {
                totalPoints += startingGpa * startingCredits;
                totalCredits += startingCredits;
            }

            return totalCredits <= 0 ? 0.0 : totalPoints / totalCredits;
        }

        // /* ---------- PTK status ---------- */

        /// <summary>
        /// PTK has two real numbers, not one: 3.5 to get invited, 3.0 to stay
        /// a member in good standing (per MSTC's Beta Chi Theta bylaws).
        /// Safe = at/above the invite GPA. Watch = a member in good standing
        /// but below the invite bar. AtRisk = below good standing, membership
        /// is actually on the line.
        /// </summary>
        public GpaStatus GetStatus(double currentGpa, double goodStandingGpa, double initiationGpa)
        {
            if (currentGpa >= initiationGpa)
                return GpaStatus.Safe;

            if (currentGpa >= goodStandingGpa)
                return GpaStatus.Watch;

            return GpaStatus.AtRisk;
        }

        /// <summary>Same as GetStatus, using the real PTK lines so pages don't each keep their own copy.</summary>
        public GpaStatus GetPtkStatus(double currentGpa) => GetStatus(currentGpa, PtkGoodStandingGpa, PtkInitiationGpa);
    }
}
