using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_CLIENT access (read only). Two implementations: <see cref="SmartClientRepository"/> (Oracle) and
/// <see cref="LocalFile.LocalFileSmartClientRepository"/> (local JSON file, demo only). Chosen by Storage:Provider.
/// </summary>
public interface ISmartClientRepository
{
    /// <summary>The app with this client_id, or null when it is not registered.</summary>
    Task<SmartClientRow?> FindAsync(string clientId, CancellationToken cancellationToken);
}
