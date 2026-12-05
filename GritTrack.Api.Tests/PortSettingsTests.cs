using System.Text.RegularExpressions;

namespace GritTrack.Api.Tests;

// the API port lives in four places (launchSettings, the app's ApiSettings, the Postman files).
// if they drift apart the app silently can't find the API, so check they all agree
public class PortSettingsTests
{
    // every regex here gets a time limit, so a weird file can never hang the test run
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    // Windows hands ports from 49152 up to random stuff and sometimes reserves them,
    // which is what broke 49227 (socket error 10013). stay below that
    private const int FirstDynamicPort = 49152;

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "GritTrack.slnx")))
            folder = folder.Parent;

        return folder?.FullName ?? throw new InvalidOperationException("Couldn't find GritTrack.slnx above the test folder.");
    }

    private static int ReadFirstPort(string relativePath, string pattern)
    {
        string text = File.ReadAllText(Path.Combine(FindRepositoryRoot(), relativePath));
        Match match = Regex.Match(text, pattern, RegexOptions.None, RegexTimeout);
        Assert.True(match.Success, $"No port found in {relativePath}");
        return int.Parse(match.Groups[1].Value);
    }

    private static int LaunchSettingsHttpsPort() =>
        ReadFirstPort("GritTrack.Api/Properties/launchSettings.json", @"https://localhost:(\d+)");

    [Fact]
    public void AppApiPort_MatchesLaunchSettingsHttpsPort()
    {
        int appPort = ReadFirstPort("GritTrack/Services/Api/ApiSettings.cs", @"ApiPort\s*=\s*(\d+)");

        Assert.Equal(LaunchSettingsHttpsPort(), appPort);
    }

    [Theory]
    [InlineData("GritTrack.Api/postman/GritTrack-AuthOn.postman_environment.json")]
    [InlineData("GritTrack.Api/postman/GritTrack-AuthOff.postman_environment.json")]
    [InlineData("GritTrack.Api/postman/GritTrack.postman_collection.json")]
    public void PostmanBaseUrl_MatchesLaunchSettingsHttpsPort(string relativePath)
    {
        int postmanPort = ReadFirstPort(relativePath, @"https://localhost:(\d+)");

        Assert.Equal(LaunchSettingsHttpsPort(), postmanPort);
    }

    [Fact]
    public void ApiPorts_StayOutOfTheWindowsDynamicRange()
    {
        int httpsPort = LaunchSettingsHttpsPort();
        int httpPort = ReadFirstPort("GritTrack.Api/Properties/launchSettings.json", @"http://localhost:(\d+)");

        Assert.True(httpsPort < FirstDynamicPort, $"https port {httpsPort} is in the dynamic range");
        Assert.True(httpPort < FirstDynamicPort, $"http port {httpPort} is in the dynamic range");
    }
}
