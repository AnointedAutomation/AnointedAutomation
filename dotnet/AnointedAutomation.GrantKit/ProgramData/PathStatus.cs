// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.ProgramData
{
    /// <summary>What a program-data path found when it was resolved against a document.
    /// <see cref="Unknown"/> is the undetermined value and is never a result of a resolved path.</summary>
    public enum PathStatus
    {
        /// <summary>The path was not resolved, or the result is not determined.</summary>
        Unknown = 0,

        /// <summary>The path reached a value.</summary>
        Found = 1,

        /// <summary>The document has no property, index or filter match on the way.</summary>
        Missing = 2,

        /// <summary>The path meets a value of a different shape, for example a property of a string.</summary>
        TypeMismatch = 3
    }
}
