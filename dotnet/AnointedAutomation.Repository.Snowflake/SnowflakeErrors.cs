// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Data.Common;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Error-code extraction and secret redaction for provider messages.</summary>
public static class SnowflakeErrors
{
    private static readonly Regex SecretPattern = new(
        "(?<key>\\b(?:password|pwd|token|private_key|private_key_path)\\b)\\s*=\\s*[^;]*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromSeconds(10));

    /// <summary>Replaces connection-string secret values with a placeholder.</summary>
    /// <param name="message">Message that may contain credentials.</param>
    /// <returns>The redacted message.</returns>
    public static string Redact(string message)
    {
        return SecretPattern.Replace(message, "${key}=***");
    }

    /// <summary>Reads a provider SQLSTATE or error code when the exception exposes one.</summary>
    /// <param name="exception">Provider exception.</param>
    /// <returns>The error code, or null when no code is available.</returns>
    public static string? TryGetErrorCode(Exception exception)
    {
        PropertyInfo? sqlState = exception.GetType().GetProperty(
            "SqlState",
            BindingFlags.Public | BindingFlags.Instance);
        if (sqlState != null)
        {
            string? code = sqlState.GetValue(exception) as string;
            if (code != null && code.Length > 0)
            {
                return code;
            }

            return null;
        }

        DbException? dbException = exception as DbException;
        if (dbException != null && dbException.ErrorCode != 0)
        {
            return dbException.ErrorCode.ToString(CultureInfo.InvariantCulture);
        }

        return null;
    }
}