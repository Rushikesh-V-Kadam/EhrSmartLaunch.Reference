using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data.LocalFile;

/// <summary>
/// DEMO ONLY: PA_SMART_CLIENT from LocalData/PA_SMART_CLIENT.json. Read only, like the Oracle version:
/// add or change a payer app by editing the file (the change is used on the next call, no restart needed).
/// </summary>
public class LocalFileSmartClientRepository : ISmartClientRepository
{
    private readonly LocalFileTableStore _store;

    /// <summary>Created by dependency injection.</summary>
    public LocalFileSmartClientRepository(LocalFileTableStore store)
    {
        _store = store;
    }

    /// <inheritdoc />
    public async Task<SmartClientRow?> FindAsync(string clientId, CancellationToken cancellationToken)
    {
        List<SmartClientFileRecord> records;
        await _store.EnterAsync(cancellationToken);
        try
        {
            records = await _store.ReadAllAsync<SmartClientFileRecord>(LocalFileTableStore.ClientTable, cancellationToken);
        }
        finally
        {
            _store.Exit();
        }

        foreach (SmartClientFileRecord record in records)
        {
            // CLIENT_ID is the primary key: exact (case-sensitive) match, as in Oracle.
            if (string.Equals(record.ClientId, clientId, StringComparison.Ordinal))
            {
                return ToRow(record);
            }
        }
        return null;
    }

    private static SmartClientRow ToRow(SmartClientFileRecord record)
    {
        SmartClientRow row = new SmartClientRow();
        row.ClientId = record.ClientId;
        row.InsurancePlanId = record.InsurancePlanId;
        row.ClientName = record.ClientName;
        row.ClientType = string.IsNullOrWhiteSpace(record.ClientType) ? "public" : record.ClientType;
        row.ClientSecretHash = record.ClientSecretHash;
        row.AllowedScopes = record.AllowedScopes;
        row.Enabled = record.Enabled == 1;
        if (record.RedirectUris != null)
        {
            row.RedirectUris = record.RedirectUris;
        }
        return row;
    }
}
