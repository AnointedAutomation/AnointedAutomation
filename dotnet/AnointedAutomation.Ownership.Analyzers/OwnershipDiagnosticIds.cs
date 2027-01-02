// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The diagnostic ids shipped by the AnointedAutomation.Ownership.Analyzers package.
    /// </summary>
    public static class OwnershipDiagnosticIds
    {
        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>
        /// AA1013: conflicting captures in concurrent operations.
        /// </summary>
        public const string ConflictingCapture = "AA1013";

        /// <summary>
        /// AA1000: invalid ownership configuration.
        /// </summary>
        public const string InvalidConfiguration = "AA1000";

        /// <summary>
        /// AA1001: use after move.
        /// </summary>
        public const string UseAfterMove = "AA1001";
    }
}
