using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace EhrSmartLaunch.Reference.Data;

/// <summary>
/// Small helpers to add parameters and read columns, so the repositories stay short.
/// All parameters are bound by name; TIMESTAMP values are always UTC.
/// </summary>
public static class OracleValues
{
    /// <summary>Adds a VARCHAR2 input parameter (null = DBNull).</summary>
    public static void AddText(OracleCommand command, string name, string? value)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.Varchar2);
        parameter.Value = value == null ? DBNull.Value : value;
        command.Parameters.Add(parameter);
    }

    /// <summary>Adds a CLOB input parameter (null = DBNull).</summary>
    public static void AddClob(OracleCommand command, string name, string? value)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.Clob);
        parameter.Value = value == null ? DBNull.Value : value;
        command.Parameters.Add(parameter);
    }

    /// <summary>Adds a NUMBER(10) input parameter (null = DBNull).</summary>
    public static void AddInt(OracleCommand command, string name, int? value)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.Int32);
        if (value.HasValue)
        {
            parameter.Value = value.Value;
        }
        else
        {
            parameter.Value = DBNull.Value;
        }
        command.Parameters.Add(parameter);
    }

    /// <summary>Adds a TIMESTAMP input parameter holding UTC.</summary>
    public static void AddUtc(OracleCommand command, string name, DateTime valueUtc)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.TimeStamp);
        parameter.Value = DateTime.SpecifyKind(valueUtc, DateTimeKind.Unspecified);
        command.Parameters.Add(parameter);
    }

    /// <summary>Adds a VARCHAR2 output parameter (for DELETE ... RETURNING ... INTO).</summary>
    public static OracleParameter AddTextOut(OracleCommand command, string name, int size)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.Varchar2, size);
        parameter.Direction = System.Data.ParameterDirection.Output;
        command.Parameters.Add(parameter);
        return parameter;
    }

    /// <summary>Adds a TIMESTAMP output parameter.</summary>
    public static OracleParameter AddUtcOut(OracleCommand command, string name)
    {
        OracleParameter parameter = new OracleParameter(name, OracleDbType.TimeStamp);
        parameter.Direction = System.Data.ParameterDirection.Output;
        command.Parameters.Add(parameter);
        return parameter;
    }

    /// <summary>Reads a text column (VARCHAR2 or CLOB); null when DB NULL.</summary>
    public static string? Text(OracleDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }
        return reader.GetString(ordinal);
    }

    /// <summary>Reads a NUMBER column as int; null when DB NULL.</summary>
    public static int? Int(OracleDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }
        return Convert.ToInt32(reader.GetValue(ordinal));
    }

    /// <summary>Reads a TIMESTAMP column as UTC; null when DB NULL.</summary>
    public static DateTime? Utc(OracleDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }
        return DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);
    }

    /// <summary>Value of a VARCHAR2 output parameter; null when DB NULL.</summary>
    public static string? OutText(OracleParameter parameter)
    {
        if (parameter.Value == null || parameter.Value == DBNull.Value)
        {
            return null;
        }
        if (parameter.Value is OracleString oracleString)
        {
            if (oracleString.IsNull)
            {
                return null;
            }
            return oracleString.Value;
        }
        return parameter.Value.ToString();
    }

    /// <summary>Value of a TIMESTAMP output parameter as UTC; null when DB NULL.</summary>
    public static DateTime? OutUtc(OracleParameter parameter)
    {
        if (parameter.Value == null || parameter.Value == DBNull.Value)
        {
            return null;
        }
        if (parameter.Value is OracleTimeStamp timeStamp)
        {
            if (timeStamp.IsNull)
            {
                return null;
            }
            return DateTime.SpecifyKind(timeStamp.Value, DateTimeKind.Utc);
        }
        return DateTime.SpecifyKind(Convert.ToDateTime(parameter.Value), DateTimeKind.Utc);
    }
}
