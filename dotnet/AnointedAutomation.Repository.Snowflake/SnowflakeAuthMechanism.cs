// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Client authentication mechanism supplied by the caller's connection.</summary>
public enum SnowflakeAuthMechanism
{
    /// <summary>No mechanism is configured by this helper; credentials come from the connection.</summary>
    None = 0,

    /// <summary>Key-pair authentication.</summary>
    KeyPair = 1,

    /// <summary>OAuth authentication.</summary>
    OAuth = 2,

    /// <summary>External browser authentication.</summary>
    ExternalBrowser = 3,

    /// <summary>JSON web token authentication.</summary>
    JsonWebToken = 4
}