// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Explicit parameterized INSERT, UPDATE and DELETE helpers.</summary>
public static class SnowflakeDml
{
    /// <summary>Deletes one row with a bound key parameter.</summary>
    /// <param name="session">Scoped session.</param>
    /// <param name="table">Target table or qualified name.</param>
    /// <param name="keyColumn">Primary or business key column.</param>
    /// <param name="keyValue">Key value; must be non-null.</param>
    /// <param name="options">Command options.</param>
    /// <param name="cancellationToken">Cancels the statement.</param>
    /// <returns>Rows affected.</returns>
    public static Task<int> DeleteAsync(
        this SnowflakeSession session,
        string table,
        string keyColumn,
        object? keyValue,
        SnowflakeCommandOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyColumn);
        (string sql, List<SnowflakeParameter> parameters) = BuildDelete(table, keyColumn, keyValue);
        return session.ExecuteNonQueryAsync(sql, parameters, options, cancellationToken);
    }

    /// <summary>Inserts rows with bound parameters.</summary>
    /// <param name="session">Scoped session.</param>
    /// <param name="table">Target table or qualified name.</param>
    /// <param name="columns">Non-empty, unique column names.</param>
    /// <param name="rows">Non-empty rows; each has one value per column.</param>
    /// <param name="options">Command options.</param>
    /// <param name="cancellationToken">Cancels the statement.</param>
    /// <returns>Rows affected.</returns>
    public static Task<int> InsertAsync(
        this SnowflakeSession session,
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<object?[]> rows,
        SnowflakeCommandOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        (string sql, List<SnowflakeParameter> parameters) = BuildInsert(table, columns, rows);
        return session.ExecuteNonQueryAsync(sql, parameters, options, cancellationToken);
    }

    /// <summary>Updates one row with bound parameters.</summary>
    /// <param name="session">Scoped session.</param>
    /// <param name="table">Target table or qualified name.</param>
    /// <param name="update">Assignments and values; the key column cannot be assigned.</param>
    /// <param name="keyColumn">Primary or business key column.</param>
    /// <param name="keyValue">Key value; must be non-null.</param>
    /// <param name="options">Command options.</param>
    /// <param name="cancellationToken">Cancels the statement.</param>
    /// <returns>Rows affected.</returns>
    public static Task<int> UpdateAsync(
        this SnowflakeSession session,
        string table,
        SnowflakeUpdateValues update,
        string keyColumn,
        object? keyValue,
        SnowflakeCommandOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        ArgumentNullException.ThrowIfNull(update);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyColumn);
        (string sql, List<SnowflakeParameter> parameters) = BuildUpdate(
            table,
            update,
            keyColumn,
            keyValue);
        return session.ExecuteNonQueryAsync(sql, parameters, options, cancellationToken);
    }

    private static (string Sql, List<SnowflakeParameter> Parameters) BuildDelete(
        string table,
        string keyColumn,
        object? keyValue)
    {
        const string name = "@p0";
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>
        {
            SnowflakeParameter.FromValue(name, keyValue)
        };
        string sql = "DELETE FROM "
            + SnowflakeIdentifier.QuoteQualified(table)
            + " WHERE "
            + SnowflakeIdentifier.Quote(keyColumn)
            + " = "
            + name;
        return (sql, parameters);
    }

    private static (string Sql, List<SnowflakeParameter> Parameters) BuildInsert(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<object?[]> rows)
    {
        List<string> quotedColumns = QuoteColumns(columns);
        if (rows.Count == 0)
        {
            throw new ArgumentException("At least one row is required.", nameof(rows));
        }

        StringBuilder values = new StringBuilder();
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>();
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            object?[] row = rows[rowIndex];
            if (row.Length != columns.Count)
            {
                throw new InvalidOperationException(
                    "Each row must have one value per source column.");
            }

            if (rowIndex > 0)
            {
                values.Append(", ");
            }

            values.Append("(");
            for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                if (columnIndex > 0)
                {
                    values.Append(", ");
                }

                string name = "@p"
                    + (rowIndex * columns.Count + columnIndex).ToString(CultureInfo.InvariantCulture);
                values.Append(name);
                parameters.Add(SnowflakeParameter.FromValue(name, row[columnIndex]));
            }

            values.Append(")");
        }

        string sql = "INSERT INTO "
            + SnowflakeIdentifier.QuoteQualified(table)
            + " ("
            + string.Join(", ", quotedColumns)
            + ") VALUES "
            + values;
        return (sql, parameters);
    }

    private static (string Sql, List<SnowflakeParameter> Parameters) BuildUpdate(
        string table,
        SnowflakeUpdateValues update,
        string keyColumn,
        object? keyValue)
    {
        List<string> quotedAssignments = QuoteColumns(update.Assignments);
        HashSet<string> assignmentSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (string column in update.Assignments)
        {
            assignmentSet.Add(column);
        }

        if (assignmentSet.Contains(keyColumn))
        {
            throw new ArgumentException("The key column cannot be assigned.", nameof(update));
        }

        StringBuilder assignments = new StringBuilder();
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>(update.Values.Count + 1);
        for (int index = 0; index < quotedAssignments.Count; index++)
        {
            if (index > 0)
            {
                assignments.Append(", ");
            }

            string name = "@p" + index.ToString(CultureInfo.InvariantCulture);
            assignments.Append(quotedAssignments[index]).Append(" = ").Append(name);
            parameters.Add(SnowflakeParameter.FromValue(name, update.Values[index]));
        }

        string keyName = "@p" + quotedAssignments.Count.ToString(CultureInfo.InvariantCulture);
        parameters.Add(SnowflakeParameter.FromValue(keyName, keyValue));
        string sql = "UPDATE "
            + SnowflakeIdentifier.QuoteQualified(table)
            + " SET "
            + assignments
            + " WHERE "
            + SnowflakeIdentifier.Quote(keyColumn)
            + " = "
            + keyName;
        return (sql, parameters);
    }

    private static List<string> QuoteColumns(IReadOnlyList<string> columns)
    {
        if (columns.Count == 0)
        {
            throw new ArgumentException("At least one column is required.", nameof(columns));
        }

        List<string> quoted = new List<string>(columns.Count);
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string column in columns)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(column);
            if (!seen.Add(column))
            {
                throw new ArgumentException("Columns must be unique.", nameof(columns));
            }

            quoted.Add(SnowflakeIdentifier.Quote(column));
        }

        return quoted;
    }
}
// Jesus is King ✝️