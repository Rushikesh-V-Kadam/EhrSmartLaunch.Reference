using System.Text.Json;
using Oracle.ManagedDataAccess.Client;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// PA_SMART_LAUNCH: one row per click on the DTR button.
/// Written by A1 (INSERT), read by S1 and S3 (SELECT of a not-expired row), marked by S1 (FIRST_USED_AT).
/// </summary>
public class SmartLaunchRepository : ISmartLaunchRepository
{
    private const string InsertSql =
        "INSERT INTO PA_SMART_LAUNCH (LAUNCH_ID, INSURANCE_PLAN_ID, PATIENT_ID, ENCOUNTER_ID, USER_PRACTITIONER_ID, " +
        "                             COVERAGE_ID, ORDERS_JSON, APP_URL, APP_CONTEXT, CREATED_AT, EXPIRES_AT, FIRST_USED_AT) " +
        "VALUES (:launchId, :insurancePlanId, :patientId, :encounterId, :userPractitionerId, " +
        "        :coverageId, :ordersJson, :appUrl, :appContext, :createdAt, :expiresAt, NULL)";

    // Only a launch that has not expired is returned; an expired launch behaves as unknown.
    private const string SelectValidSql =
        "SELECT LAUNCH_ID, INSURANCE_PLAN_ID, PATIENT_ID, ENCOUNTER_ID, USER_PRACTITIONER_ID, COVERAGE_ID, " +
        "       ORDERS_JSON, APP_URL, APP_CONTEXT, CREATED_AT, EXPIRES_AT, FIRST_USED_AT " +
        "  FROM PA_SMART_LAUNCH " +
        " WHERE LAUNCH_ID = :launchId " +
        "   AND EXPIRES_AT > :nowUtc";

    // Sets FIRST_USED_AT only once (audit: when the payer app first used the launch).
    private const string MarkUsedSql =
        "UPDATE PA_SMART_LAUNCH SET FIRST_USED_AT = :nowUtc " +
        " WHERE LAUNCH_ID = :launchId AND FIRST_USED_AT IS NULL";

    // Any launch, also an expired one: S3 needs the context even when the 15 minutes ended during sign-in,
    // because the one-time code (2 minutes) already proves the launch was valid at S1.
    private const string SelectAnySql =
        "SELECT LAUNCH_ID, INSURANCE_PLAN_ID, PATIENT_ID, ENCOUNTER_ID, USER_PRACTITIONER_ID, COVERAGE_ID, " +
        "       ORDERS_JSON, APP_URL, APP_CONTEXT, CREATED_AT, EXPIRES_AT, FIRST_USED_AT " +
        "  FROM PA_SMART_LAUNCH " +
        " WHERE LAUNCH_ID = :launchId";

    private readonly OracleConnectionFactory _connections;

    /// <summary>Created by dependency injection.</summary>
    public SmartLaunchRepository(OracleConnectionFactory connections)
    {
        _connections = connections;
    }

    /// <summary>A1: inserts a new launch row.</summary>
    public async Task InsertAsync(SmartLaunchRow row, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = InsertSql;
        OracleValues.AddText(command, "launchId", row.LaunchId);
        OracleValues.AddInt(command, "insurancePlanId", row.InsurancePlanId);
        OracleValues.AddText(command, "patientId", row.PatientId);
        OracleValues.AddText(command, "encounterId", row.EncounterId);
        OracleValues.AddText(command, "userPractitionerId", row.UserPractitionerId);
        OracleValues.AddText(command, "coverageId", row.CoverageId);
        OracleValues.AddClob(command, "ordersJson", JsonSerializer.Serialize(row.Orders));
        OracleValues.AddText(command, "appUrl", row.AppUrl);
        OracleValues.AddClob(command, "appContext", row.AppContext);
        OracleValues.AddUtc(command, "createdAt", row.CreatedAt);
        OracleValues.AddUtc(command, "expiresAt", row.ExpiresAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>S1: the launch when it exists and has not expired; otherwise null.</summary>
    public async Task<SmartLaunchRow?> FindValidAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = SelectValidSql;
        OracleValues.AddText(command, "launchId", launchId);
        OracleValues.AddUtc(command, "nowUtc", nowUtc);
        return await ReadOneAsync(command, cancellationToken);
    }

    /// <summary>S3: the launch whatever its expiry (the code was checked first); null when it does not exist.</summary>
    public async Task<SmartLaunchRow?> FindAsync(string launchId, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = SelectAnySql;
        OracleValues.AddText(command, "launchId", launchId);
        return await ReadOneAsync(command, cancellationToken);
    }

    /// <summary>S1: sets FIRST_USED_AT when it is still empty.</summary>
    public async Task MarkFirstUsedAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        using OracleConnection connection = await _connections.OpenAsync(cancellationToken);
        using OracleCommand command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = MarkUsedSql;
        OracleValues.AddText(command, "launchId", launchId);
        OracleValues.AddUtc(command, "nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<SmartLaunchRow?> ReadOneAsync(OracleCommand command, CancellationToken cancellationToken)
    {
        using OracleDataReader reader = (OracleDataReader)await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        SmartLaunchRow row = new SmartLaunchRow();
        row.LaunchId = OracleValues.Text(reader, "LAUNCH_ID") ?? string.Empty;
        row.InsurancePlanId = OracleValues.Int(reader, "INSURANCE_PLAN_ID") ?? 0;
        row.PatientId = OracleValues.Text(reader, "PATIENT_ID") ?? string.Empty;
        row.EncounterId = OracleValues.Text(reader, "ENCOUNTER_ID");
        row.UserPractitionerId = OracleValues.Text(reader, "USER_PRACTITIONER_ID");
        row.CoverageId = OracleValues.Text(reader, "COVERAGE_ID");
        row.AppUrl = OracleValues.Text(reader, "APP_URL") ?? string.Empty;
        row.AppContext = OracleValues.Text(reader, "APP_CONTEXT");
        row.CreatedAt = OracleValues.Utc(reader, "CREATED_AT") ?? DateTime.MinValue;
        row.ExpiresAt = OracleValues.Utc(reader, "EXPIRES_AT") ?? DateTime.MinValue;
        row.FirstUsedAt = OracleValues.Utc(reader, "FIRST_USED_AT");

        string? ordersJson = OracleValues.Text(reader, "ORDERS_JSON");
        if (!string.IsNullOrWhiteSpace(ordersJson))
        {
            List<LaunchOrder>? orders = JsonSerializer.Deserialize<List<LaunchOrder>>(ordersJson);
            if (orders != null)
            {
                row.Orders = orders;
            }
        }
        return row;
    }
}
