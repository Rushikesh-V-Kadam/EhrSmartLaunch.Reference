namespace EhrSmartLaunch.Reference.Data.LocalFile;

/// <summary>DEMO ONLY: makes times read from the local files UTC, whatever way they were written in the file.</summary>
public static class LocalFileTime
{
    /// <summary>The same moment as UTC. A time without a zone in the file is taken as UTC (like the Oracle TIMESTAMP columns).</summary>
    public static DateTime AsUtc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
        {
            return value;
        }
        if (value.Kind == DateTimeKind.Local)
        {
            return value.ToUniversalTime();
        }
        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    /// <summary>Nullable version of <see cref="AsUtc(DateTime)"/>.</summary>
    public static DateTime? AsUtc(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }
        return AsUtc(value.Value);
    }
}
