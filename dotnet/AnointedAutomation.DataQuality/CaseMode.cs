// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// The letter case a <see cref="CaseNormalizer"/> changes a value to.
    /// </summary>
    public enum CaseMode
    {
        /// <summary>No case mode was set; <see cref="CaseNormalizer"/> rejects it.</summary>
        Unknown = 0,

        /// <summary>Changes letters to upper case with the invariant culture.</summary>
        Upper = 1,

        /// <summary>Changes letters to lower case with the invariant culture.</summary>
        Lower = 2
    }
}
