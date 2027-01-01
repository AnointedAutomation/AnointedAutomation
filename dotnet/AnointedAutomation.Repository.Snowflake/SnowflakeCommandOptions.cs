// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Per-command timeouts, tags and metadata. No row data is carried.</summary>
public class SnowflakeCommandOptions
{
    /// <summary>Creates command options.</summary>
    /// <param name="commandTimeoutSeconds">ADO.NET command timeout in seconds; must be positive.</param>
    /// <param name="statementTimeoutSeconds">Snowflake statement timeout in seconds; must be positive.</param>
    /// <param name="tags">Optional job metadata tags.</param>
    /// <param name="application">Optional application name.</param>
    /// <param name="queryTag">Optional query tag; overrides the joined tags when supplied.</param>
    public SnowflakeCommandOptions(
        int commandTimeoutSeconds,
        int statementTimeoutSeconds,
        IEnumerable<string>? tags = null,
        string? application = null,
        string? queryTag = null)
    {
        if (commandTimeoutSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(commandTimeoutSeconds));
        }

        if (statementTimeoutSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(statementTimeoutSeconds));
        }

        CommandTimeoutSeconds = commandTimeoutSeconds;
        StatementTimeoutSeconds = statementTimeoutSeconds;
        if (tags == null)
        {
            Tags = Array.Empty<string>();
        }
        else
        {
            Tags = CopyTags(tags);
        }
        Application = application;
        QueryTag = queryTag;
        ValidateOptionalText(Application, nameof(application));
        ValidateOptionalText(QueryTag, nameof(queryTag));
    }

    /// <summary>Optional application name.</summary>
    public string? Application { get; }

    /// <summary>ADO.NET command timeout in seconds.</summary>
    public int CommandTimeoutSeconds { get; }

    /// <summary>Optional query tag.</summary>
    public string? QueryTag { get; }

    /// <summary>The query tag to set, or null when no tag is supplied.</summary>
    public string? ResolvedQueryTag
    {
        get
        {
            if (QueryTag != null)
            {
                return QueryTag;
            }

            if (Tags.Count == 0)
            {
                return null;
            }

            return string.Join(";", Tags);
        }
    }

    /// <summary>Snowflake statement timeout in seconds.</summary>
    public int StatementTimeoutSeconds { get; }

    /// <summary>Job metadata tags.</summary>
    public IReadOnlyList<string> Tags { get; }

    private static IReadOnlyList<string> CopyTags(IEnumerable<string> tags)
    {
        List<string> copied = new List<string>();
        foreach (string tag in tags)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(tag);
            copied.Add(tag);
        }

        return copied;
    }

    private static void ValidateOptionalText(string? value, string name)
    {
        if (value != null && value.Length == 0)
        {
            throw new ArgumentException("Must not be empty when supplied.", name);
        }
    }
}