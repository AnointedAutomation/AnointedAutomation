// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Diagnostic IDs for the ownership analyzers.
    /// </summary>
    /// <remarks>RS2008: every diagnostic descriptor must be listed in the analyzer release tracking files.</remarks>
    internal static class OwnershipDiagnosticIds
    {
        /// <summary>AA1008: Abandoned owner at exit</summary>
        public const string AbandonedOwner = "AA1008";

        /// <summary>The category every diagnostic in this package reports under.</summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>AA1005: Double release</summary>
        public const string DoubleRelease = "AA1005";

        /// <summary>AA1001: Use after move</summary>
        public const string UseAfterMove = "AA1001";

        /// <summary>AA1004: Use after release</summary>
        public const string UseAfterRelease = "AA1004";
    }
}
