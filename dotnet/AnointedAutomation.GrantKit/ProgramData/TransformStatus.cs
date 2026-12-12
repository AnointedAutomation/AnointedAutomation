// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.ProgramData
{
    /// <summary>What a named transform did with a value. <see cref="Unknown"/> is the undetermined value: it means the
    /// transform name is not one of the transforms, or its argument cannot be read.</summary>
    public enum TransformStatus
    {
        /// <summary>The transform is unknown, or its argument cannot be read.</summary>
        Unknown = 0,

        /// <summary>The transform read the value and wrote text.</summary>
        Ok = 1,

        /// <summary>The value is not the shape the transform reads.</summary>
        TypeMismatch = 2
    }
}
