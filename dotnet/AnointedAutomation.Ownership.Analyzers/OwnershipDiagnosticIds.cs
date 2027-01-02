// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The diagnostic ids of the AnointedAutomation.Ownership.Analyzers package. The analyzer carries no reference
    /// to the Ownership assembly; ownership types are recognized by metadata name only.
    /// </summary>
    public static class OwnershipDiagnosticIds
    {
        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>
        /// AA1000: invalid ownership configuration or a failed ownership analysis.
        /// </summary>
        public const string InvalidConfiguration = "AA1000";

        /// <summary>
        /// AA1001: use of an owner after it was moved.
        /// </summary>
        public const string UseAfterMove = "AA1001";

        /// <summary>
        /// AA1007: an unannotated metadata call receives an owner in strict mode.
        /// </summary>
        public const string OwnerEscape = "AA1007";
    }
}
