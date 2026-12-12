// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>What a named transform did with the values it was given. <see cref="None"/> is the undetermined value
    /// and is never the result of an applied transform.</summary>
    public enum TransformStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The transform read its values and wrote text.</summary>
        Value = 1,

        /// <summary>The transform found nothing to write, for example the average of no values.</summary>
        NoValue = 2,

        /// <summary>The values are not the shape the transform reads.</summary>
        TypeMismatch = 3
    }
}
