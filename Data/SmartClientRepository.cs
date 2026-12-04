using System.Text.Json;
using Oracle.ManagedDataAccess.Client;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_CLIENT: the payer DTR apps that may sign in.
/// The EHR team inserts the rows manually when a payer is onboarded; this application only READS them (S1, S3).
/// </summary>
public class SmartClientRepository : ISmartClientRepository
{
    private const string SelectSql =
        "SELECT CLIENT_ID, INSURANCE_PLAN_ID, CLIENT_NAME, CLIENT_TYPE, CLIENT_SECRET_HASH, " +
        "       REDIRECT_URIS_JSON, ALLOWED_SCOPES, ENABLED " +
        "  FROM PA_SMART_CLIENT " +
        " WHERE CLIENT_ID = :clientId";

    private readonly OracleConnectionFactory _connections;

    /// <summary>Created by dependency injection.</summary>
    public SmartClientRepository(OracleConnectionFactory connections)
    {
        _connections = connections;
    }

    /// <summary>The app with this client_id, or null when it is not registered.</summary>
    public async Task<SmartClientRow?> FindAsync(string clientId, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = SelectSql;
        OracleValues.AddText(command, "clientId", clientId);

        using OracleDataReader reader = (OracleDataReader)await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        SmartClientRow row = new SmartClientRow();
        row.ClientId = OracleValues.Text(reader, "CLIENT_ID") ?? string.Empty;
        row.InsurancePlanId = OracleValues.Int(reader, "INSURANCE_PLAN_ID");
        row.ClientName = OracleValues.Text(reader, "CLIENT_NAME");
        row.ClientType = OracleValues.Text(reader, "CLIENT_TYPE") ?? "public";
        row.ClientSecretHash = OracleValues.Text(reader, "CLIENT_SECRET_HASH");
        row.AllowedScopes = OracleValues.Text(reader, "ALLOWED_SCOPES");
        int? enabled = OracleValues.Int(reader, "ENABLED");
        row.Enabled = enabled.HasValue && enabled.Value == 1;

        string? urisJson = OracleValues.Text(reader, "REDIRECT_URIS_JSON");
        if (!string.IsNullOrWhiteSpace(urisJson))
        {
            List<string>? uris = JsonSerializer.Deserialize<List<string>>(urisJson);
            if (uris != null)
            {
                row.RedirectUris = uris;
            }
        }
        return row;
    }
}
