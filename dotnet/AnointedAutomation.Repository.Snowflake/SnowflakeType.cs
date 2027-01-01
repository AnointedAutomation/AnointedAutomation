// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Snowflake data type used to bind a typed parameter.</summary>
public enum SnowflakeType
{
    /// <summary>No type selected; a parameter cannot use it.</summary>
    Unknown = 0,

    /// <summary>Text or VARCHAR.</summary>
    Text = 1,

    /// <summary>Boolean.</summary>
    Boolean = 2,

    /// <summary>Sixty-four-bit integer stored as NUMBER.</summary>
    Int64 = 3,

    /// <summary>Fixed-point NUMBER that keeps its precision and scale.</summary>
    Decimal = 4,

    /// <summary>Floating-point FLOAT.</summary>
    Double = 5,

    /// <summary>DATE.</summary>
    Date = 6,

    /// <summary>TIMESTAMP_NTZ.</summary>
    TimestampNtz = 7,

    /// <summary>TIMESTAMP_LTZ.</summary>
    TimestampLtz = 8,

    /// <summary>TIMESTAMP_TZ.</summary>
    TimestampTz = 9,

    /// <summary>VARIANT.</summary>
    Variant = 10,

    /// <summary>ARRAY.</summary>
    Array = 11,

    /// <summary>OBJECT.</summary>
    Object = 12,

    /// <summary>BINARY.</summary>
    Binary = 13
}
// Jesus is King ✝️