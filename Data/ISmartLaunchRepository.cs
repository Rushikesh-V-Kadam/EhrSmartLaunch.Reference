using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_LAUNCH access. Two implementations: <see cref="SmartLaunchRepository"/> (Oracle) and
/// <see cref="LocalFile.LocalFileSmartLaunchRepository"/> (local JSON file, demo only). Chosen by Storage:Provider.
/// </summary>
public interface ISmartLaunchRepository
{
    /// <summary>A1: inserts a new launch row.</summary>
    Task InsertAsync(SmartLaunchRow row, CancellationToken cancellationToken);

    /// <summary>S1: the launch when it exists and has not expired; otherwise null.</summary>
    Task<SmartLaunchRow?> FindValidAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>S3: the launch whatever its expiry; null when it does not exist.</summary>
    Task<SmartLaunchRow?> FindAsync(string launchId, CancellationToken cancellationToken);

    /// <summary>S1: sets FIRST_USED_AT when it is still empty.</summary>
    Task MarkFirstUsedAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken);
}
