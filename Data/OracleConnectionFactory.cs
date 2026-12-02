using Oracle.ManagedDataAccess.Client;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// Opens connections to the EHR Oracle database (connection string "EhrOracle").
/// Connection pooling is done by the Oracle driver, so open one connection per operation and dispose it.
/// </summary>
public class OracleConnectionFactory
{
    private readonly string _connectionString;

    /// <summary>Created by dependency injection.</summary>
    public OracleConnectionFactory(IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("EhrOracle");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'EhrOracle' is missing.");
        }
        _connectionString = connectionString;
    }

    /// <summary>Opens a new connection. The caller disposes it.</summary>
    public async Task<OracleConnection> OpenAsync(CancellationToken cancellationToken)
    {
        OracleConnection connection = new OracleConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
