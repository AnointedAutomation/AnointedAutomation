// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The diagnostic descriptors reported by <see cref="OwnershipAnalyzer"/>.
    /// </summary>
    internal static class OwnershipDescriptors
    {
        private const string HelpLinkBase = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/";

        /// <summary>
        /// AA1006: a lease-derived value escapes its scope.
        /// </summary>
        internal static readonly DiagnosticDescriptor BorrowEscape = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.BorrowEscape,
            title: "Borrow outlives its scope",
            messageFormat: "Borrow outlives its scope: the lease-derived value escapes",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A lease-derived value cannot outlive the lease scope.",
            helpLinkUri: HelpLinkBase + "AA1006.md");

        /// <summary>
        /// AA1000: the ownership configuration is invalid.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidConfiguration = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.InvalidConfiguration,
            title: "Invalid ownership configuration",
            messageFormat: "Invalid ownership configuration: {0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The ownership configuration is invalid.",
            helpLinkUri: HelpLinkBase + "AA1000.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1007: an owner escapes without an explicit ownership transfer.
        /// </summary>
        internal static readonly DiagnosticDescriptor OwnerEscape = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.OwnerEscape,
            title: "Unauthorized ownership escape",
            messageFormat: "Unauthorized ownership escape: transfer ownership explicitly",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An owner cannot escape without an explicit ownership transfer.",
            helpLinkUri: HelpLinkBase + "AA1007.md");

        /// <summary>
        /// AA1001: a resource is used after it was moved.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseAfterMove = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.UseAfterMove,
            title: "Use after move",
            messageFormat: "Use after move{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource that has been moved cannot be used. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLinkBase + "AA1001.md");
    }
}
