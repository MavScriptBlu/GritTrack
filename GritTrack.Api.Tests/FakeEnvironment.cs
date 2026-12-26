using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace GritTrack.Api.Tests;

// just enough of the hosting environment for a JSON repo to find its folder
internal sealed class FakeEnvironment(string contentRoot) : IWebHostEnvironment
{
    public string ContentRootPath { get; set; } = contentRoot;
    public string WebRootPath { get; set; } = contentRoot;
    public string EnvironmentName { get; set; } = "Testing";
    public string ApplicationName { get; set; } = "GritTrack.Api.Tests";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
