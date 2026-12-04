using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Data.LocalFile;

/// <summary>
/// DEMO ONLY: PA_SMART_LAUNCH in LocalData/PA_SMART_LAUNCH.json. Same rules as the Oracle version
/// (A1 inserts, S1 reads a not-expired launch and sets FIRST_USED_AT once, S3 reads any launch).
/// </summary>
public class LocalFileSmartLaunchRepository : ISmartLaunchRepository
{
    private readonly LocalFileTableStore _store;

    /// <summary>Created by dependency injection.</summary>
    public LocalFileSmartLaunchRepository(LocalFileTableStore store)
    {
        _store = store;
    }

    /// <inheritdoc />
    public async Task InsertAsync(SmartLaunchRow row, CancellationToken cancellationToken)
    {
        await _store.EnterAsync(cancellationToken);
        try
        {
            List<SmartLaunchFileRecord> records = await _store.ReadAllAsync<SmartLaunchFileRecord>(LocalFileTableStore.LaunchTable, cancellationToken);
            // Same as the primary key PK_PA_SMART_LAUNCH in Oracle.
            if (IndexOf(records, row.LaunchId) >= 0)
            {
                throw new InvalidOperationException("A launch with LAUNCH_ID " + row.LaunchId + " already exists.");
            }
            records.Add(ToRecord(row));
            await _store.WriteAllAsync(LocalFileTableStore.LaunchTable, records, cancellationToken);
        }
        finally
        {
            _store.Exit();
        }
    }

    /// <inheritdoc />
    public async Task<SmartLaunchRow?> FindValidAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        SmartLaunchRow? row = await FindAsync(launchId, cancellationToken);
        if (row == null)
        {
            return null;
        }
        // Same as "AND EXPIRES_AT > :nowUtc": an expired launch behaves as unknown.
        if (row.ExpiresAt <= LocalFileTime.AsUtc(nowUtc))
        {
            return null;
        }
        return row;
    }

    /// <inheritdoc />
    public async Task<SmartLaunchRow?> FindAsync(string launchId, CancellationToken cancellationToken)
    {
        List<SmartLaunchFileRecord> records;
        await _store.EnterAsync(cancellationToken);
        try
        {
            records = await _store.ReadAllAsync<SmartLaunchFileRecord>(LocalFileTableStore.LaunchTable, cancellationToken);
        }
        finally
        {
            _store.Exit();
        }

        int index = IndexOf(records, launchId);
        if (index < 0)
        {
            return null;
        }
        return ToRow(records[index]);
    }

    /// <inheritdoc />
    public async Task MarkFirstUsedAsync(string launchId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await _store.EnterAsync(cancellationToken);
        try
        {
            List<SmartLaunchFileRecord> records = await _store.ReadAllAsync<SmartLaunchFileRecord>(LocalFileTableStore.LaunchTable, cancellationToken);
            int index = IndexOf(records, launchId);
            // Same as "WHERE LAUNCH_ID = :launchId AND FIRST_USED_AT IS NULL".
            if (index >= 0 && !records[index].FirstUsedAt.HasValue)
            {
                records[index].FirstUsedAt = LocalFileTime.AsUtc(nowUtc);
                await _store.WriteAllAsync(LocalFileTableStore.LaunchTable, records, cancellationToken);
            }
        }
        finally
        {
            _store.Exit();
        }
    }

    private static int IndexOf(List<SmartLaunchFileRecord> records, string launchId)
    {
        for (int i = 0; i < records.Count; i++)
        {
            if (string.Equals(records[i].LaunchId, launchId, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static SmartLaunchFileRecord ToRecord(SmartLaunchRow row)
    {
        SmartLaunchFileRecord record = new SmartLaunchFileRecord();
        record.LaunchId = row.LaunchId;
        record.InsurancePlanId = row.InsurancePlanId;
        record.PatientId = row.PatientId;
        record.EncounterId = row.EncounterId;
        record.UserPractitionerId = row.UserPractitionerId;
        record.CoverageId = row.CoverageId;
        record.Orders = row.Orders;
        record.AppUrl = row.AppUrl;
        record.AppContext = row.AppContext;
        record.CreatedAt = LocalFileTime.AsUtc(row.CreatedAt);
        record.ExpiresAt = LocalFileTime.AsUtc(row.ExpiresAt);
        record.FirstUsedAt = LocalFileTime.AsUtc(row.FirstUsedAt);
        return record;
    }

    private static SmartLaunchRow ToRow(SmartLaunchFileRecord record)
    {
        SmartLaunchRow row = new SmartLaunchRow();
        row.LaunchId = record.LaunchId;
        row.InsurancePlanId = record.InsurancePlanId;
        row.PatientId = record.PatientId;
        row.EncounterId = record.EncounterId;
        row.UserPractitionerId = record.UserPractitionerId;
        row.CoverageId = record.CoverageId;
        if (record.Orders != null)
        {
            row.Orders = record.Orders;
        }
        else
        {
            row.Orders = new List<LaunchOrder>();
        }
        row.AppUrl = record.AppUrl;
        row.AppContext = record.AppContext;
        row.CreatedAt = LocalFileTime.AsUtc(record.CreatedAt);
        row.ExpiresAt = LocalFileTime.AsUtc(record.ExpiresAt);
        row.FirstUsedAt = LocalFileTime.AsUtc(record.FirstUsedAt);
        return row;
    }
}
