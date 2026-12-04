using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_AUTH_CODE access. Two implementations: <see cref="SmartAuthCodeRepository"/> (Oracle) and
/// <see cref="LocalFile.LocalFileSmartAuthCodeRepository"/> (local JSON file, demo only). Chosen by Storage:Provider.
/// </summary>
public interface ISmartAuthCodeRepository
{
    /// <summary>S2: saves a new code (only its hash).</summary>
    Task InsertAsync(SmartAuthCodeRow row, CancellationToken cancellationToken);

    /// <summary>S3: reads and deletes the code in one step; null when unknown or already used.</summary>
    Task<SmartAuthCodeRow?> TakeAsync(string codeHash, CancellationToken cancellationToken);
}
