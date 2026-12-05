using GritTrack.Models;
using GritTrack.Services;

namespace GritTrack.App.Tests;

public class GpaCalculatorServiceTests
{
    private readonly GpaCalculatorService _calculator = new();

    [Theory]
    [InlineData("A", 4.0)]
    [InlineData("B+", 3.3)]
    [InlineData("c-", 1.7)]
    [InlineData("F", 0.0)]
    public void GetGradePoints_KnowsTheLetterGrades(string letter, double expected)
    {
        Assert.Equal(expected, _calculator.GetGradePoints(letter));
    }

    [Fact]
    public void CalculateGpa_WeighsCoursesByCredits()
    {
        List<Course> courses = new List<Course>
        {
            new() { Credits = 3, GradePoints = 4.0 },
            new() { Credits = 1, GradePoints = 2.0 }
        };

        Assert.Equal(3.5, _calculator.CalculateGpa(courses), 2);
    }

    [Fact]
    public void CalculateGpa_WithNoCourses_IsZero()
    {
        Assert.Equal(0, _calculator.CalculateGpa(new List<Course>()));
    }

    [Fact]
    public void CalculateGpa_WithStartingGpa_BlendsItInByCredits()
    {
        List<Course> courses = new List<Course> { new() { Credits = 3, GradePoints = 4.0 } };

        // 3 credits at 4.0 plus 3 old credits at 3.0 = 3.5
        Assert.Equal(3.5, _calculator.CalculateGpa(courses, startingGpa: 3.0, startingCredits: 3), 2);
    }

    [Theory]
    [InlineData(3.8, GpaStatus.Safe)]
    [InlineData(3.5, GpaStatus.Safe)]
    [InlineData(3.2, GpaStatus.Watch)]
    [InlineData(2.9, GpaStatus.AtRisk)]
    public void GetPtkStatus_UsesThePtkLines(double gpa, GpaStatus expectedStatus)
    {
        Assert.Equal(expectedStatus, _calculator.GetPtkStatus(gpa));
    }
}
