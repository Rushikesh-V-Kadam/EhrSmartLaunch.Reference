using Oracle.ManagedDataAccess.Client;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_AUTH_CODE: one-time authorization codes.
/// Written by S2 (INSERT); used by S3, which reads AND deletes the row in ONE statement, so a code works only once
/// even when two token requests arrive at the same time.
/// </summary>
public class SmartAuthCodeRepository : ISmartAuthCodeRepository
{
    private const string InsertSql =
        "INSERT INTO PA_SMART_AUTH_CODE (CODE_HASH, CLIENT_ID, REDIRECT_URI, SCOPE, CODE_CHALLENGE, LAUNCH_ID, " +
        "                                USER_ID, PRACTITIONER_ID, EXPIRES_AT) " +
        "VALUES (:codeHash, :clientId, :redirectUri, :scope, :codeChallenge, :launchId, :userId, :practitionerId, :expiresAt)";

    private const string TakeSql =
        "DELETE FROM PA_SMART_AUTH_CODE WHERE CODE_HASH = :codeHash " +
        "RETURNING CLIENT_ID, REDIRECT_URI, SCOPE, CODE_CHALLENGE, LAUNCH_ID, USER_ID, PRACTITIONER_ID, EXPIRES_AT " +
        "INTO :outClientId, :outRedirectUri, :outScope, :outCodeChallenge, :outLaunchId, :outUserId, :outPractitionerId, :outExpiresAt";

    private readonly OracleConnectionFactory _connections;

    /// <summary>Created by dependency injection.</summary>
    public SmartAuthCodeRepository(OracleConnectionFactory connections)
    {
        _connections = connections;
    }

    /// <summary>S2: saves a new code (only its hash).</summary>
    public async Task InsertAsync(SmartAuthCodeRow row, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = InsertSql;
        OracleValues.AddText(command, "codeHash", row.CodeHash);
        OracleValues.AddText(command, "clientId", row.ClientId);
        OracleValues.AddText(command, "redirectUri", row.RedirectUri);
        OracleValues.AddText(command, "scope", row.Scope);
        OracleValues.AddText(command, "codeChallenge", row.CodeChallenge);
        OracleValues.AddText(command, "launchId", row.LaunchId);
        OracleValues.AddText(command, "userId", row.UserId);
        OracleValues.AddText(command, "practitionerId", row.PractitionerId);
        OracleValues.AddUtc(command, "expiresAt", row.ExpiresAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// S3: reads and deletes the code in one statement. Returns null when no row had this hash
    /// (unknown or already used). The caller still checks EXPIRES_AT, the client and the redirect URI.
    /// </summary>
    public async Task<SmartAuthCodeRow?> TakeAsync(string codeHash, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = TakeSql;
        OracleValues.AddText(command, "codeHash", codeHash);
        OracleParameter clientId = OracleValues.AddTextOut(command, "outClientId", 100);
        OracleParameter redirectUri = OracleValues.AddTextOut(command, "outRedirectUri", 2000);
        OracleParameter scope = OracleValues.AddTextOut(command, "outScope", 2000);
        OracleParameter codeChallenge = OracleValues.AddTextOut(command, "outCodeChallenge", 128);
        OracleParameter launchId = OracleValues.AddTextOut(command, "outLaunchId", 64);
        OracleParameter userId = OracleValues.AddTextOut(command, "outUserId", 200);
        OracleParameter practitionerId = OracleValues.AddTextOut(command, "outPractitionerId", 64);
        OracleParameter expiresAt = OracleValues.AddUtcOut(command, "outExpiresAt");

        int deleted = await command.ExecuteNonQueryAsync(cancellationToken);
        if (deleted != 1)
        {
            return null;
        }

        SmartAuthCodeRow row = new SmartAuthCodeRow();
        row.CodeHash = codeHash;
        row.ClientId = OracleValues.OutText(clientId) ?? string.Empty;
        row.RedirectUri = OracleValues.OutText(redirectUri) ?? string.Empty;
        row.Scope = OracleValues.OutText(scope) ?? string.Empty;
        row.CodeChallenge = OracleValues.OutText(codeChallenge) ?? string.Empty;
        row.LaunchId = OracleValues.OutText(launchId) ?? string.Empty;
        row.UserId = OracleValues.OutText(userId) ?? string.Empty;
        row.PractitionerId = OracleValues.OutText(practitionerId);
        row.ExpiresAt = OracleValues.OutUtc(expiresAt) ?? DateTime.MinValue;
        return row;
    }
}
