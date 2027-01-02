// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The descriptors of this analyzer package. Each one has category AnointedAutomation.Ownership, default
    /// Warning, is enabled by default, and links to its doc page.
    /// </summary>
    internal static class OwnershipDescriptors
    {
        private const string HelpLinkBase = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers";

        internal static readonly DiagnosticDescriptor InvalidConfiguration = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.InvalidConfiguration,
            title: "Invalid ownership configuration",
            messageFormat: "Invalid ownership configuration: {0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The ownership configuration is invalid.",
            helpLinkUri: HelpLinkBase + "/docs/AA1000.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        internal static readonly DiagnosticDescriptor OwnerEscape = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.OwnerEscape,
            title: "Unauthorized ownership escape",
            messageFormat: "Unauthorized ownership escape: the call is unannotated metadata and receives an owner",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "In strict mode, passing an owner to a method declared in metadata without an ownership annotation can escape ownership.",
            helpLinkUri: HelpLinkBase + "/docs/AA1007.md");

        internal static readonly DiagnosticDescriptor UseAfterMove = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.UseAfterMove,
            title: "Use after move",
            messageFormat: "Use after move: the owner was moved on some path",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An owner that was moved cannot be used. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLinkBase + "/docs/AA1001.md");
    }
}
