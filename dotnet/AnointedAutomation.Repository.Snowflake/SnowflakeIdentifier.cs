// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Scoped identifier quoting for Snowflake (double quotes, case-sensitive when quoted).</summary>
public static class SnowflakeIdentifier
{
    /// <summary>Quote a string literal, doubling embedded single quotes.</summary>
    public static string Literal(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";
    }

    /// <summary>Quote and join identifiers.</summary>
    public static string Qualified(params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (parts.Length == 0)
        {
            throw new ArgumentException("At least one part is required.", nameof(parts));
        }

        string[] quoted = new string[parts.Length];
        for (int index = 0; index < parts.Length; index++)
        {
            quoted[index] = Quote(parts[index]);
        }

        return string.Join(".", quoted);
    }

    /// <summary>Quote a single identifier.</summary>
    public static string Quote(string identifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        if (identifier.Contains('"'))
        {
            throw new ArgumentException("Identifier cannot contain a double quote.", nameof(identifier));
        }

        StringBuilder builder = new StringBuilder(identifier.Length + 2);
        builder.Append('"');
        builder.Append(identifier);
        builder.Append('"');
        return builder.ToString();
    }

    /// <summary>Quote a one, two or three part identifier, splitting on dots.</summary>
    /// <param name="value">Unqualified, schema-qualified or database-qualified name.</param>
    /// <returns>Dotted quoted identifier.</returns>
    internal static string QuoteQualified(string value)
    {
        string[] parts = value.Split('.');
        if (parts.Length < 1 || parts.Length > 3)
        {
            throw new ArgumentException("Identifier must be a one, two or three part name.", nameof(value));
        }

        foreach (string part in parts)
        {
            Quote(part);
        }

        return Qualified(parts);
    }
}
// Jesus is King ✝️