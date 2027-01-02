// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Snowflake table kind. Unknown means the kind was not determined.</summary>
public enum SnowflakeTableKind
{
    /// <summary>The kind is unknown and no capability may be claimed.</summary>
    Unknown = 0,

    /// <summary>A standard table with unenforced primary key, unique and foreign key constraints.</summary>
    Standard = 1,

    /// <summary>A hybrid table with enforced constraints and row-level locking.</summary>
    Hybrid = 2
}

