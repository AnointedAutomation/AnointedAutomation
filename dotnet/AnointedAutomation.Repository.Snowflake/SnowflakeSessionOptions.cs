// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Session defaults and explicit authentication mechanism. No secrets are stored here.</summary>
public sealed class SnowflakeSessionOptions : SnowflakeCommandOptions
{
    /// <summary>Creates session options.</summary>
    /// <param name="authMechanism">Authentication mechanism of the caller's connection.</param>
    /// <param name="commandTimeoutSeconds">Per-command timeout in seconds; must be positive.</param>
    /// <param name="statementTimeoutSeconds">Snowflake statement timeout in seconds; must be positive.</param>
    /// <param name="tags">Optional job metadata tags; no row data is carried.</param>
    /// <param name="application">Optional application name.</param>
    /// <param name="queryTag">Optional query tag.</param>
    public SnowflakeSessionOptions(
        SnowflakeAuthMechanism authMechanism,
        int commandTimeoutSeconds,
        int statementTimeoutSeconds,
        IEnumerable<string>? tags = null,
        string? application = null,
        string? queryTag = null)
        : base(commandTimeoutSeconds, statementTimeoutSeconds, tags, application, queryTag)
    {
        AuthMechanism = authMechanism;
    }

    /// <summary>Authentication mechanism of the caller's connection.</summary>
    public SnowflakeAuthMechanism AuthMechanism { get; }
}