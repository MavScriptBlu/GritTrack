using System.Text.Json;

namespace GritTrack.Services.Offline
{
    /// <summary>
    /// One small JSON file. a missing or broken file reads as "empty",
    /// and writes go to a temp file first so a crash can't leave half a file.
    /// </summary>
    public class JsonFile<T> where T : new()
    {
        private readonly string _path;

        /// <summary>Takes the full path of the file this one reads and writes.</summary>
        public JsonFile(string path)
        {
            _path = path;
        }

        /// <summary>Reads the file, or hands back a fresh empty one if it's missing or broken.</summary>
        public async Task<T> ReadAsync()
        {
            try
            {
                if (!File.Exists(_path))
                    return new T();

                string json = await File.ReadAllTextAsync(_path);
                return JsonSerializer.Deserialize<T>(json) ?? new T();
            }
            catch (Exception exception) when (exception is IOException or JsonException)
            {
                return new T();
            }
        }

        /// <summary>Writes to a temp file, then swaps it in, so the real file is always whole.</summary>
        public async Task WriteAsync(T value)
        {
            string tempPath = _path + ".tmp";
            await File.WriteAllTextAsync(tempPath, JsonSerializer.Serialize(value));
            File.Move(tempPath, _path, overwrite: true);
        }
    }
}
