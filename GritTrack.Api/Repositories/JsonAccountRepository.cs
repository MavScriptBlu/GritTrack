using System.Text.Json;
using GritTrack.Api.Models;

namespace GritTrack.Api.Repositories;

/// <summary>
/// Stores accounts in a JSON file (Data/accounts.json, gitignored). Good for local dev, not for production.
/// One lock around the file, same as the course file.
/// </summary>
public class JsonAccountRepository : IAccountRepository
{
    // /* ---------- setup ---------- */

    private readonly string _filePath;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>Points at Data/accounts.json under the app folder and makes the Data folder if it's missing.</summary>
    public JsonAccountRepository(IWebHostEnvironment environment)
    {
        string dataFolder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(dataFolder);
        _filePath = Path.Combine(dataFolder, "accounts.json");
    }

    // /* ---------- reads ---------- */

    /// <inheritdoc />
    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => (await ReadWithLockAsync(cancellationToken)).FirstOrDefault(account => account.Id == id);

    /// <inheritdoc />
    public async Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        => (await ReadWithLockAsync(cancellationToken)).FirstOrDefault(account => account.Email == email);

    /// <inheritdoc />
    public async Task<bool> AnyAsync(CancellationToken cancellationToken)
        => (await ReadWithLockAsync(cancellationToken)).Count > 0;

    // /* ---------- writes ---------- */

    /// <inheritdoc />
    public async Task<bool> AddAsync(Account account, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            // check and save under the same lock, so two sign ups can't both grab one email
            List<Account> accounts = await ReadAllAsync(cancellationToken);
            if (accounts.Any(existing => existing.Email == account.Email))
                return false;

            accounts.Add(account);

            // temp file first, then swap it in. no half-written files
            string tempPath = _filePath + ".tmp";
            await File.WriteAllTextAsync(tempPath, JsonSerializer.Serialize(accounts, SerializerOptions), CancellationToken.None);
            File.Move(tempPath, _filePath, overwrite: true);
            return true;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    // /* ---------- file helpers ---------- */

    /// <summary>Waits its turn, then reads the file.</summary>
    private async Task<List<Account>> ReadWithLockAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            return await ReadAllAsync(cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <summary>
    /// Reads every account. The caller must hold the lock. No file yet = nobody signed up yet.
    /// A broken file blows up on purpose (the course file starts fresh instead): starting
    /// over here would lock everyone out and hand the "first account" spot to a stranger.
    /// </summary>
    private async Task<List<Account>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            return new List<Account>();

        await using FileStream stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<Account>>(stream, SerializerOptions, cancellationToken) ?? new List<Account>();
    }
}
