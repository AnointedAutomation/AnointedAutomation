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
        /// AA1013: conflicting captures in concurrent operations.
        /// </summary>
        internal static readonly DiagnosticDescriptor ConflictingCapture = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.ConflictingCapture,
            title: "Conflicting capture in concurrent operation",
            messageFormat: "Conflicting capture in concurrent operation: {0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An owner or lease captured by a concurrent delegate conflicts with the caller or another concurrent delegate, or a read lease view is not thread-shareable.",
            helpLinkUri: HelpLinkBase + "AA1013.md");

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
