// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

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
        /// AA1009: a lease must not stay live across an <c>await</c> or a <c>yield return</c>/<c>yield break</c>.
        /// </summary>
        public const string LeaseAcrossSuspension = "AA1009";
    }
}
