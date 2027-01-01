// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// The kind of a typed ETL value. Distinguishes absent from null from empty string.
    /// </summary>
    public enum FieldValueKind
    {
        /// <summary>The value is not known / not set.</summary>
        Unknown = 0,
        /// <summary>The field was not present in the source record.</summary>
        Absent = 1,
        /// <summary>The field was present with an explicit null.</summary>
        Null = 2,
        /// <summary>A UTF-8 string value.</summary>
        String = 3,
        /// <summary>A boolean value.</summary>
        Boolean = 4,
        /// <summary>A 64-bit integer value.</summary>
        Int64 = 5,
        /// <summary>A decimal value preserved without binary floating conversion.</summary>
        Decimal = 6,
        /// <summary>A UTC or offset-aware timestamp.</summary>
        DateTimeOffset = 7,
        /// <summary>Opaque binary bytes.</summary>
        Binary = 8,
        /// <summary>A JSON object or array (nested document value).</summary>
        Json = 9,
        /// <summary>A MongoDB ObjectId preserved as its 24-hex representation without string coercion.</summary>
        ObjectId = 10,
        /// <summary>A double-precision floating value preserved when decimal conversion would be lossy.</summary>
        Double = 11,
    }
}
