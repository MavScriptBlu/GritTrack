namespace GritTrack.Api.Configuration;

/// <summary>The two places courses can live. appsettings.json "DataSource" picks one when the app starts.</summary>
public static class DataSources
{
    /// <summary>Courses live in Data/courses.json. Quick and easy for local dev.</summary>
    public const string Json = "Json";

    /// <summary>Courses live in a SQL Server database (the docker container).</summary>
    public const string SqlServer = "SqlServer";
}
