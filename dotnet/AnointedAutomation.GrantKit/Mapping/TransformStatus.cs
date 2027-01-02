// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What one transform did with one set of values. 0 is <see cref="None"/>, the unset value; a real outcome is
    /// <see cref="Value"/>, <see cref="NoValue"/> or <see cref="TypeMismatch"/>.
    /// </summary>
    public enum TransformStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The transform wrote a text.</summary>
        Value = 1,

        /// <summary>There is no value to write, so the report leaves the field empty.</summary>
        NoValue = 2,

        /// <summary>The values have the wrong shape for the transform, so the mapper reports a type-mismatch finding.</summary>
        TypeMismatch = 3,
    }
}
