namespace EhrSmartLaunch.Reference.Configuration;

/// <summary>
/// Section "Storage": where the three SMART tables are kept.
///   Oracle    = the EHR Oracle database (connection string "EhrOracle"). Use this in the EHR application.
///   LocalFile = one JSON file per table in <see cref="LocalFileFolder"/>. DEMO ONLY, until the client's database is ready.
/// </summary>
public class StorageSettings
{
    /// <summary>Name of the configuration section.</summary>
    public const string SectionName = "Storage";

    /// <summary>Value of <see cref="Provider"/> for the Oracle database.</summary>
    public const string OracleProvider = "Oracle";

    /// <summary>Value of <see cref="Provider"/> for the local JSON files (demo).</summary>
    public const string LocalFileProvider = "LocalFile";

    /// <summary>Oracle or LocalFile.</summary>
    public string Provider { get; set; } = OracleProvider;

    /// <summary>
    /// LocalFile only: folder of the table files (PA_SMART_CLIENT.json, PA_SMART_LAUNCH.json, PA_SMART_AUTH_CODE.json).
    /// A relative path is taken from the application folder (content root).
    /// </summary>
    public string LocalFileFolder { get; set; } = "LocalData";

    /// <summary>true when Provider = LocalFile (case ignored).</summary>
    public bool IsLocalFile
    {
        get { return string.Equals(Provider, LocalFileProvider, StringComparison.OrdinalIgnoreCase); }
    }

    /// <summary>true when Provider = Oracle (case ignored).</summary>
    public bool IsOracle
    {
        get { return string.Equals(Provider, OracleProvider, StringComparison.OrdinalIgnoreCase); }
    }
}
