namespace GritTrack.PageModels
{
    /// <summary>
    /// One upcoming assignment in the what-if GPA simulator. The slider on the
    /// page moves ExpectedPoints, and OnScoreChanged tells the list page to
    /// redo the projected GPA.
    /// </summary>
    public class SimulatedAssignmentItem : BaseViewModel
    {
        /// <summary>Which real assignment this slider stands for.</summary>
        public int AssignmentId { get; set; }
        /// <summary>Which course it belongs to, so the right grade moves.</summary>
        public int CourseId { get; set; }
        /// <summary>The course code shown next to the slider.</summary>
        public string CourseCode { get; set; } = string.Empty;
        /// <summary>The assignment's name.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>The most points it's worth, which is also the top of the slider.</summary>
        public double PointsPossible { get; set; }

        private double _expectedPoints;
        /// <summary>The score you're pretending to get. Kept between 0 and PointsPossible.</summary>
        public double ExpectedPoints
        {
            get => _expectedPoints;
            set
            {
                // can't score above what the assignment is worth
                double clampedPoints = Math.Clamp(value, 0, PointsPossible);
                if (SetProperty(ref _expectedPoints, clampedPoints))
                {
                    OnPropertyChanged(nameof(ExpectedPercent));
                    OnScoreChanged?.Invoke();
                }
            }
        }

        /// <summary>That pretend score as a whole percent.</summary>
        public double ExpectedPercent => PointsPossible > 0 ? Math.Round((ExpectedPoints / PointsPossible) * 100) : 0;

        /// <summary>The list page hooks in here so it can redo the GPA every time a slider moves.</summary>
        public Action? OnScoreChanged { get; set; }
    }
}
