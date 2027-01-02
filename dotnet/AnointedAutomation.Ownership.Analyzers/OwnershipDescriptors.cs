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
        /// AA1000: the ownership configuration is invalid.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidConfiguration = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule1,
            title: "Invalid ownership configuration",
            messageFormat: "Invalid ownership configuration: {0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The ownership configuration is invalid.",
            helpLinkUri: HelpLinkBase + "AA1000.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1015: a linear struct value is implicitly copied.
        /// </summary>
        internal static readonly DiagnosticDescriptor LinearCopy = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule16,
            title: "Implicit copy of a linear value",
            messageFormat: "The linear value '{0}' is implicitly copied; pass by ref/in/out/scoped ref, use Move, or mark the method with ReturnsOwnership",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A value of a [Linear] struct type must not be copied by assignment, by-value argument, tuple construction, with-expression, or by-value return from a method without [ReturnsOwnership].",
            helpLinkUri: HelpLinkBase + "AA1015.md");

        /// <summary>
        /// AA1011: a tracked owner or lease local is copied without being tracked.
        /// </summary>
        internal static readonly DiagnosticDescriptor UntrackedAlias = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule12,
            title: "Untracked alias of an owner or lease",
            messageFormat: "The owner or lease '{0}' is copied without being tracked; use Move() to transfer ownership",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A tracked owner or lease local must not be copied into another local, tuple element or deconstruction, nor passed twice in one call. Move() is the only way to hand an owner to another local.",
            helpLinkUri: HelpLinkBase + "AA1011.md");

        /// <summary>
        /// AA1001: a resource is used after it was moved.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseAfterMove = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule2,
            title: "Use after move",
            messageFormat: "Use after move{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource that has been moved cannot be used. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLinkBase + "AA1001.md");
    }
}
