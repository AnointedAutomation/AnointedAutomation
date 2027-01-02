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
        /// The id of the borrow escape rule (AA1006).
        /// </summary>
        public const string BorrowEscape = "AA1006";

        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>
        /// The id used when ownership analysis fails during required validation (AA1000).
        /// </summary>
        public const string InvalidConfiguration = "AA1000";

        /// <summary>
        /// The id of the owner escape rule (AA1007).
        /// </summary>
        public const string OwnerEscape = "AA1007";

        /// <summary>
        /// The id of the use after move rule (AA1001).
        /// </summary>
        public const string UseAfterMove = "AA1001";
    }
}