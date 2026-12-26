using System.Text.Json;
using GritTrack.Api.Models;
using GritTrack.Api.Repositories;

namespace GritTrack.Api.Tests;

// the real JSON account file, pointed at a throwaway folder
public class JsonAccountRepositoryTests : IDisposable
{
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "grittrack-tests-" + Guid.NewGuid().ToString("N"));
    private readonly JsonAccountRepository _repository;

    public JsonAccountRepositoryTests()
    {
        Directory.CreateDirectory(_contentRoot);
        _repository = new JsonAccountRepository(new FakeEnvironment(_contentRoot));
    }

    public void Dispose() => Directory.Delete(_contentRoot, recursive: true);

    private static Account NewAccount(string email) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        PasswordHash = "scrambled",
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task Accounts_SurviveARestart()
    {
        Account account = NewAccount("blu@example.com");
        Assert.False(await _repository.AnyAsync(CancellationToken.None));

        Assert.True(await _repository.AddAsync(account, CancellationToken.None));

        // a brand new repository on the same folder, like the API starting again tomorrow
        JsonAccountRepository afterRestart = new JsonAccountRepository(new FakeEnvironment(_contentRoot));
        Assert.True(await afterRestart.AnyAsync(CancellationToken.None));
        Assert.Equal(account.Id, (await afterRestart.GetByEmailAsync("blu@example.com", CancellationToken.None))!.Id);
        Assert.Equal("scrambled", (await afterRestart.GetByIdAsync(account.Id, CancellationToken.None))!.PasswordHash);
    }

    [Fact]
    public async Task ManySignUpsAtOnce_WithTheSameEmail_OnlyOneWins()
    {
        IEnumerable<Task<bool>> signUps = Enumerable.Range(0, 20)
            .Select(_ => _repository.AddAsync(NewAccount("blu@example.com"), CancellationToken.None));

        bool[] results = await Task.WhenAll(signUps);

        Assert.Equal(1, results.Count(wasAdded => wasAdded));
    }

    [Fact]
    public async Task ABrokenFile_BlowsUp_InsteadOfForgettingEveryone()
    {
        string dataFile = Path.Combine(_contentRoot, "Data", "accounts.json");
        await File.WriteAllTextAsync(dataFile, "{ not json");

        await Assert.ThrowsAsync<JsonException>(() => _repository.AnyAsync(CancellationToken.None));
        await Assert.ThrowsAsync<JsonException>(() => _repository.AddAsync(NewAccount("blu@example.com"), CancellationToken.None));

        // still there, so it can be fixed by hand
        Assert.Equal("{ not json", await File.ReadAllTextAsync(dataFile));
    }
}
