namespace GritTrack.Api.Tests.Postman;

// finds files in the repo no matter where the tests run from (bin folder, Visual Studio, CI)
internal static class RepositoryFiles
{
    /// <summary>The repo's top folder (the one holding GritTrack.slnx).</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>Walks up from the test's bin folder until it finds GritTrack.slnx.</summary>
    private static string FindRoot()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "GritTrack.slnx")))
            folder = folder.Parent;

        return folder?.FullName ?? throw new InvalidOperationException("Couldn't find GritTrack.slnx above the test folder.");
    }

    /// <summary>Turns a repo path like "GritTrack.Api/postman/x.json" into a full path for this machine.</summary>
    public static string PathTo(string relativePath) => Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Reads a repo file by its repo path.</summary>
    public static string ReadAllText(string relativePath) => File.ReadAllText(PathTo(relativePath));
}
