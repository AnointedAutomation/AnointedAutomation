// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Outcome of a Snowflake command execution.</summary>
public enum SnowflakeQueryOutcome
{
    /// <summary>The outcome is not determined.</summary>
    Unknown = 0,

    /// <summary>The command was not submitted.</summary>
    NotSubmitted = 1,

    /// <summary>The command completed successfully.</summary>
    Succeeded = 2,

    /// <summary>The command failed with a known Snowflake error.</summary>
    KnownFailed = 3,

    /// <summary>The command state is partial or unknown.</summary>
    PartialUnknown = 4
}