// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>What a map found. <see cref="Unknown"/> is the undetermined value and is never written by a map.</summary>
    public enum FindingCode
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>A required field has no value.</summary>
        MissingRequired = 1,

        /// <summary>An optional field has no value.</summary>
        PathNotFound = 2,

        /// <summary>The value is not the shape the field or its transform reads.</summary>
        TypeMismatch = 3,

        /// <summary>The text was longer than the field's limit and the rest was removed.</summary>
        OverLimit = 4,

        /// <summary>The answer the field used is older than the configured age.</summary>
        StaleAnswer = 5
    }
}
