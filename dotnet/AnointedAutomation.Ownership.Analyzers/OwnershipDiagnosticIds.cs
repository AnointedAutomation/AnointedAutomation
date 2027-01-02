// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The diagnostic ids of the AnointedAutomation.Ownership.Analyzers package.
    /// </summary>
    public static class OwnershipDiagnosticIds
    {
        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>
        /// AA1000: invalid ownership configuration.
        /// </summary>
        public const string Rule1 = "AA1000";

        /// <summary>
        /// AA1009: lease across suspension.
        /// </summary>
        public const string Rule10 = "AA1009";

        /// <summary>
        /// AA1010: write through a read lease.
        /// </summary>
        public const string Rule11 = "AA1010";

        /// <summary>
        /// AA1011: untracked alias.
        /// </summary>
        public const string Rule12 = "AA1011";

        /// <summary>
        /// AA1012: raw pointer escape.
        /// </summary>
        public const string Rule13 = "AA1012";

        /// <summary>
        /// AA1013: conflicting captures in concurrent operations.
        /// </summary>
        public const string Rule14 = "AA1013";

        /// <summary>
        /// AA1014: release during lease.
        /// </summary>
        public const string Rule15 = "AA1014";

        /// <summary>
        /// AA1015: implicit linear copy.
        /// </summary>
        public const string Rule16 = "AA1015";

        /// <summary>
        /// AA1001: use after move.
        /// </summary>
        public const string Rule2 = "AA1001";

        /// <summary>
        /// AA1002: a write lease is acquired while another write lease is live.
        /// </summary>
        public const string Rule3 = "AA1002";

        /// <summary>
        /// AA1003: a read lease and a write lease overlap.
        /// </summary>
        public const string Rule4 = "AA1003";

        /// <summary>
        /// AA1004: use after release.
        /// </summary>
        public const string Rule5 = "AA1004";

        /// <summary>
        /// AA1005: double release.
        /// </summary>
        public const string Rule6 = "AA1005";

        /// <summary>
        /// AA1006: borrow escape.
        /// </summary>
        public const string Rule7 = "AA1006";

        /// <summary>
        /// AA1007: owner escape.
        /// </summary>
        public const string Rule8 = "AA1007";

        /// <summary>
        /// AA1008: abandoned owner at exit.
        /// </summary>
        public const string Rule9 = "AA1008";
    }
}