using GritTrack.Models;

namespace GritTrack.Services
{
    /// <summary>One slider in the what-if simulator: the score you picked out of what the assignment is worth.</summary>
    public sealed record SimulatedScore(int CourseId, double ExpectedPoints, double PointsPossible);

    /// <summary>One course the simulator touched, with the grade your picked scores would land it on.</summary>
    public sealed record SimulatedCourseGrade(Course Course, string ProjectedGrade, double ProjectedPercent);

    /// <summary>
    /// What the what-if math came up with. SimulatedCourses is every course (touched ones
    /// with their new grade, the rest as they are), ready to hand to the GPA math.
    /// </summary>
    public sealed record GpaSimulation(List<Course> SimulatedCourses, List<SimulatedCourseGrade> ChangedCourses);

    /// <summary>
    /// The brains of the "what if I get X% on everything coming up?" panel.
    /// Pulled out of the course list page model so the math lives in one spot
    /// and the tests can hit it without a phone.
    /// </summary>
    public class GpaSimulatorService
    {
        // /* ---------- setup ---------- */

        /// <summary>The percent every slider starts at when the panel opens.</summary>
        public const double DefaultScenarioPercent = 90;

        private readonly GpaCalculatorService _gpaCalculator;

        /// <summary>Dependency injection hands over the GPA math this leans on.</summary>
        public GpaSimulatorService(GpaCalculatorService gpaCalculator)
        {
            _gpaCalculator = gpaCalculator;
        }

        // /* ---------- picking what to simulate ---------- */

        /// <summary>
        /// True when an assignment still has a score up for grabs. Worth 0 points =
        /// nothing to simulate, so those stay out.
        /// </summary>
        public static bool IsStillUpcoming(Assignment assignment) =>
            (!assignment.IsCompleted || !assignment.PointsEarned.HasValue) && assignment.PointsPossible > 0;

        /// <summary>Points you'd get on an assignment if you scored this percent, rounded to a whole point.</summary>
        public static double PointsForPercent(double pointsPossible, double percent) =>
            Math.Round(pointsPossible * (percent / 100.0));

        // /* ---------- the what-if math ---------- */

        /// <summary>
        /// Mixes your real graded work with the scores on the sliders and figures out
        /// the grade each touched course would land on.
        /// </summary>
        public GpaSimulation Simulate(IEnumerable<Course> courses, IReadOnlyCollection<SimulatedScore> scores)
        {
            List<Course> simulatedCourses = new List<Course>();
            List<SimulatedCourseGrade> changedCourses = new List<SimulatedCourseGrade>();

            foreach (Course course in courses)
            {
                List<SimulatedScore> courseScores = scores.Where(score => score.CourseId == course.ID).ToList();

                // nothing simulated here, so this course keeps its real grade.
                // (rebuilding it from assignment points would make the GPA move
                // before you touched a single slider)
                if (courseScores.Count == 0)
                {
                    simulatedCourses.Add(course);
                    continue;
                }

                List<Assignment> gradedAssignments = course.Assignments
                    .Where(assignment => assignment.IsCompleted && assignment.PointsEarned.HasValue && assignment.PointsPossible > 0)
                    .ToList();

                // real points so far, plus the made up points from the sliders
                double pointsEarned = gradedAssignments.Sum(assignment => assignment.PointsEarned!.Value);
                double pointsPossible = gradedAssignments.Sum(assignment => assignment.PointsPossible);

                foreach (SimulatedScore score in courseScores)
                {
                    pointsEarned += score.ExpectedPoints;
                    pointsPossible += score.PointsPossible;
                }

                double percent = (pointsEarned / pointsPossible) * 100.0;
                string letterGrade = _gpaCalculator.GetLetterGradeFromPercent(percent);

                // a stripped down copy, only what the GPA math reads. the real course stays untouched
                simulatedCourses.Add(new Course
                {
                    ID = course.ID,
                    Name = course.Name,
                    Credits = course.Credits,
                    CurrentGrade = letterGrade,
                    GradePoints = _gpaCalculator.GetGradePoints(letterGrade)
                });

                changedCourses.Add(new SimulatedCourseGrade(course, letterGrade, percent));
            }

            return new GpaSimulation(simulatedCourses, changedCourses);
        }
    }
}
