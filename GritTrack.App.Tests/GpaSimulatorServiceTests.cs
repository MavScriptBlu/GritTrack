using GritTrack.Models;
using GritTrack.Services;

namespace GritTrack.App.Tests;

// /* ---------- what-if simulator math ---------- */
// this used to live inside CourseListPageModel where no test could reach it.
// now it's its own service, so these pin down how it behaves
public class GpaSimulatorServiceTests
{
    private readonly GpaSimulatorService _simulator = new(new GpaCalculatorService());

    // a 3 credit class sitting at a B, with one graded assignment (80 out of 100)
    private static Course NewCourseWithOneGradedAssignment() => new()
    {
        ID = 1,
        Name = "Mobile App Development",
        CourseCode = "CS-160",
        Credits = 3,
        CurrentGrade = "B-",
        GradePoints = 2.7,
        Assignments = new List<Assignment>
        {
            new() { ID = 10, Title = "Project 1", PointsPossible = 100, PointsEarned = 80, IsCompleted = true },
            new() { ID = 11, Title = "Final", PointsPossible = 100 }
        }
    };

    [Fact]
    public void Simulate_WithNoScores_KeepsEveryCourseAsItIs()
    {
        Course course = NewCourseWithOneGradedAssignment();

        GpaSimulation simulation = _simulator.Simulate(new List<Course> { course }, new List<SimulatedScore>());

        // no sliders = the GPA shouldn't move before anything gets touched
        Assert.Same(course, Assert.Single(simulation.SimulatedCourses));
        Assert.Empty(simulation.ChangedCourses);
    }

    [Fact]
    public void Simulate_BlendsRealPointsWithTheSliderScores()
    {
        Course course = NewCourseWithOneGradedAssignment();
        List<SimulatedScore> scores = new List<SimulatedScore> { new(CourseId: 1, ExpectedPoints: 100, PointsPossible: 100) };

        GpaSimulation simulation = _simulator.Simulate(new List<Course> { course }, scores);

        // 80 real + 100 made up out of 200 = 90%, which is an A-
        SimulatedCourseGrade changedCourse = Assert.Single(simulation.ChangedCourses);
        Assert.Equal(90, changedCourse.ProjectedPercent, 3);
        Assert.Equal("A-", changedCourse.ProjectedGrade);

        Course simulatedCourse = Assert.Single(simulation.SimulatedCourses);
        Assert.Equal(3.7, simulatedCourse.GradePoints);
        Assert.Equal(3, simulatedCourse.Credits);
    }

    [Fact]
    public void Simulate_LeavesTheRealCourseAlone()
    {
        Course course = NewCourseWithOneGradedAssignment();
        List<SimulatedScore> scores = new List<SimulatedScore> { new(CourseId: 1, ExpectedPoints: 0, PointsPossible: 100) };

        _simulator.Simulate(new List<Course> { course }, scores);

        // it's a what-if. the course on the list keeps its real grade
        Assert.Equal("B-", course.CurrentGrade);
        Assert.Equal(2.7, course.GradePoints);
    }

    [Fact]
    public void IsStillUpcoming_SkipsGradedWorkAndZeroPointAssignments()
    {
        Assert.True(GpaSimulatorService.IsStillUpcoming(new Assignment { PointsPossible = 50 }));
        Assert.False(GpaSimulatorService.IsStillUpcoming(new Assignment { PointsPossible = 50, PointsEarned = 40, IsCompleted = true }));
        Assert.False(GpaSimulatorService.IsStillUpcoming(new Assignment { PointsPossible = 0 }));
    }

    [Theory]
    [InlineData(100, 90, 90)]
    [InlineData(30, 85, 26)]
    [InlineData(40, 0, 0)]
    public void PointsForPercent_RoundsToAWholePoint(double pointsPossible, double percent, double expectedPoints)
    {
        Assert.Equal(expectedPoints, GpaSimulatorService.PointsForPercent(pointsPossible, percent));
    }
}
