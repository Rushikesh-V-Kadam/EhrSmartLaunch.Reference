using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data.LocalFile;

/// <summary>
/// DEMO ONLY: PA_SMART_AUTH_CODE in LocalData/PA_SMART_AUTH_CODE.json. S2 inserts; S3 reads AND removes the row
/// while holding the store lock, so a code works only once (same as DELETE ... RETURNING in Oracle).
/// </summary>
public class LocalFileSmartAuthCodeRepository : ISmartAuthCodeRepository
{
    private readonly LocalFileTableStore _store;

    /// <summary>Created by dependency injection.</summary>
    public LocalFileSmartAuthCodeRepository(LocalFileTableStore store)
    {
        _store = store;
    }

    /// <inheritdoc />
    public async Task InsertAsync(SmartAuthCodeRow row, CancellationToken cancellationToken)
    {
        await _store.EnterAsync(cancellationToken);
        try
        {
            List<SmartAuthCodeFileRecord> records = await _store.ReadAllAsync<SmartAuthCodeFileRecord>(LocalFileTableStore.AuthCodeTable, cancellationToken);
            // Same as the primary key PK_PA_SMART_AUTH_CODE in Oracle.
            if (IndexOf(records, row.CodeHash) >= 0)
            {
                throw new InvalidOperationException("An authorization code with this CODE_HASH already exists.");
            }
            records.Add(ToRecord(row));
            await _store.WriteAllAsync(LocalFileTableStore.AuthCodeTable, records, cancellationToken);
        }
        finally
        {
            _store.Exit();
        }
    }

    /// <inheritdoc />
    public async Task<SmartAuthCodeRow?> TakeAsync(string codeHash, CancellationToken cancellationToken)
    {
        await _store.EnterAsync(cancellationToken);
        try
        {
            List<SmartAuthCodeFileRecord> records = await _store.ReadAllAsync<SmartAuthCodeFileRecord>(LocalFileTableStore.AuthCodeTable, cancellationToken);
            int index = IndexOf(records, codeHash);
            if (index < 0)
            {
                // Unknown or already used. The caller still checks EXPIRES_AT, the client and the redirect URI.
                return null;
            }
            SmartAuthCodeFileRecord record = records[index];
            records.RemoveAt(index);
            await _store.WriteAllAsync(LocalFileTableStore.AuthCodeTable, records, cancellationToken);
            return ToRow(record);
        }
        finally
        {
            _store.Exit();
        }
    }

    private static int IndexOf(List<SmartAuthCodeFileRecord> records, string codeHash)
    {
        for (int i = 0; i < records.Count; i++)
        {
            if (string.Equals(records[i].CodeHash, codeHash, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static SmartAuthCodeFileRecord ToRecord(SmartAuthCodeRow row)
    {
        SmartAuthCodeFileRecord record = new SmartAuthCodeFileRecord();
        record.CodeHash = row.CodeHash;
        record.ClientId = row.ClientId;
        record.RedirectUri = row.RedirectUri;
        record.Scope = row.Scope;
        record.CodeChallenge = row.CodeChallenge;
        record.LaunchId = row.LaunchId;
        record.UserId = row.UserId;
        record.PractitionerId = row.PractitionerId;
        record.ExpiresAt = LocalFileTime.AsUtc(row.ExpiresAt);
        return record;
    }

    private static SmartAuthCodeRow ToRow(SmartAuthCodeFileRecord record)
    {
        SmartAuthCodeRow row = new SmartAuthCodeRow();
        row.CodeHash = record.CodeHash;
        row.ClientId = record.ClientId;
        row.RedirectUri = record.RedirectUri;
        row.Scope = record.Scope;
        row.CodeChallenge = record.CodeChallenge;
        row.LaunchId = record.LaunchId;
        row.UserId = record.UserId;
        row.PractitionerId = record.PractitionerId;
        row.ExpiresAt = LocalFileTime.AsUtc(record.ExpiresAt);
        return row;
    }
}
