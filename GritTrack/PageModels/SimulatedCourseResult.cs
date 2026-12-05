namespace GritTrack.PageModels
{
    /// <summary>
    /// One course's line in the what-if simulator: the grade you have now and
    /// the grade your simulated scores would land you at.
    /// </summary>
    public class SimulatedCourseResult
    {
        /// <summary>The course code, like "CS-160".</summary>
        public string CourseCode { get; set; } = string.Empty;
        /// <summary>The letter grade you have right now.</summary>
        public string CurrentGrade { get; set; } = string.Empty;
        /// <summary>The letter grade the pretend scores would give you.</summary>
        public string ProjectedGrade { get; set; } = string.Empty;
        /// <summary>The percent behind that projected grade.</summary>
        public double ProjectedPercent { get; set; }

        /// <summary>The whole line in one string: "CS-160: B to A- (91%)".</summary>
        public string Summary
        {
            get
            {
                string before = string.IsNullOrWhiteSpace(CurrentGrade) ? "no grade yet" : CurrentGrade;
                return $"{CourseCode}: {before} to {ProjectedGrade} ({ProjectedPercent:0}%)";
            }
        }
    }
}
