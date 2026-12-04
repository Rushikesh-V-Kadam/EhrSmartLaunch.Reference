using System.Text.Json;
using Microsoft.Extensions.Options;
using EhrSmartLaunch.Reference.Configuration;

namespace EhrSmartLaunch.Reference.Data.LocalFile;

/// <summary>
/// DEMO ONLY (Storage:Provider = LocalFile): keeps each table as a JSON array in its own file,
/// e.g. LocalData/PA_SMART_LAUNCH.json. Used while the client's Oracle tables are not ready, so the demo app can
/// call A1 and the payer app can call S1-S4. Not for production: one process only, whole file read and written per call.
/// </summary>
public class LocalFileTableStore
{
    /// <summary>File name (without .json) of table PA_SMART_CLIENT.</summary>
    public const string ClientTable = "PA_SMART_CLIENT";

    /// <summary>File name (without .json) of table PA_SMART_LAUNCH.</summary>
    public const string LaunchTable = "PA_SMART_LAUNCH";

    /// <summary>File name (without .json) of table PA_SMART_AUTH_CODE.</summary>
    public const string AuthCodeTable = "PA_SMART_AUTH_CODE";

    // One lock for all table files: every read-change-write (for example "take" of a one-time code) runs alone,
    // the same way the Oracle version uses a single statement.
    private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
    private readonly string _folder;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>Created by dependency injection (singleton).</summary>
    public LocalFileTableStore(IOptions<StorageSettings> storageOptions, IWebHostEnvironment environment)
    {
        string folder = storageOptions.Value.LocalFileFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException("Storage:LocalFileFolder is empty.");
        }
        if (!Path.IsPathRooted(folder))
        {
            folder = Path.Combine(environment.ContentRootPath, folder);
        }
        _folder = folder;
        Directory.CreateDirectory(_folder);

        _jsonOptions = new JsonSerializerOptions();
        _jsonOptions.WriteIndented = true;
        _jsonOptions.PropertyNamingPolicy = null;
        _jsonOptions.PropertyNameCaseInsensitive = true;
        _jsonOptions.ReadCommentHandling = JsonCommentHandling.Skip;
        _jsonOptions.AllowTrailingCommas = true;
    }

    /// <summary>Full path of the folder (shown in the start-up log).</summary>
    public string Folder
    {
        get { return _folder; }
    }

    /// <summary>Waits until no other call is using the files. Always call <see cref="Exit"/> in a finally block.</summary>
    public async Task EnterAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
    }

    /// <summary>Lets the next call use the files.</summary>
    public void Exit()
    {
        _lock.Release();
    }

    /// <summary>
    /// All rows of a table. A missing or empty file is an empty table.
    /// Call only between <see cref="EnterAsync"/> and <see cref="Exit"/>.
    /// </summary>
    public async Task<List<T>> ReadAllAsync<T>(string table, CancellationToken cancellationToken)
    {
        string path = PathOf(table);
        if (!File.Exists(path))
        {
            return new List<T>();
        }

        string json = await File.ReadAllTextAsync(path, cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<T>();
        }

        try
        {
            List<T>? rows = JsonSerializer.Deserialize<List<T>>(json, _jsonOptions);
            if (rows == null)
            {
                return new List<T>();
            }
            return rows;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("The local table file " + path + " is not a valid JSON array: " + ex.Message, ex);
        }
    }

    /// <summary>
    /// Replaces all rows of a table. Writes a temporary file first and then swaps it in, so a failed write never
    /// leaves a half-written table. Call only between <see cref="EnterAsync"/> and <see cref="Exit"/>.
    /// </summary>
    public async Task WriteAllAsync<T>(string table, List<T> rows, CancellationToken cancellationToken)
    {
        string path = PathOf(table);
        string tempPath = path + ".tmp";
        string json = JsonSerializer.Serialize(rows, _jsonOptions);
        await File.WriteAllTextAsync(tempPath, json, cancellationToken);
        File.Move(tempPath, path, true);
    }

    private string PathOf(string table)
    {
        return Path.Combine(_folder, table + ".json");
    }
}
