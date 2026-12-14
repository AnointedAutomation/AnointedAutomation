// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The <c>System.StringComparison</c> value the AA0002 code fix writes. The option name in .editorconfig is
    /// <c>aa0002.default_comparison</c>.
    /// </summary>
    public enum StringComparisonMode
    {
        /// <summary>
        /// Compares bytes, the only rule that is the same on every machine.
        /// </summary>
        Ordinal,

        /// <summary>
        /// Compares bytes after folding case.
        /// </summary>
        OrdinalIgnoreCase,

        /// <summary>
        /// Compares with the invariant culture.
        /// </summary>
        InvariantCulture,

        /// <summary>
        /// Compares with the invariant culture after folding case.
        /// </summary>
        InvariantCultureIgnoreCase,

        /// <summary>
        /// Compares with the current culture. Its result can differ between machines.
        /// </summary>
        CurrentCulture,

        /// <summary>
        /// Compares with the current culture after folding case. Its result can differ between machines.
        /// </summary>
        CurrentCultureIgnoreCase
    }
}
