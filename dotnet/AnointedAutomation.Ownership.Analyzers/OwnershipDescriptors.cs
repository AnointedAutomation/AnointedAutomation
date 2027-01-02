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
        /// AA1008: an owned resource is not released at method exit.
        /// </summary>
        internal static readonly DiagnosticDescriptor AbandonedOwner = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule9,
            title: "Abandoned owner at exit",
            messageFormat: "Owned resource abandoned at method exit",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An owned resource must be released, transferred or returned before the method exits.",
            helpLinkUri: HelpLinkBase + "AA1008.md");

        /// <summary>
        /// AA1005: a resource is released more than once.
        /// </summary>
        internal static readonly DiagnosticDescriptor DoubleRelease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule6,
            title: "Double release",
            messageFormat: "Double release",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A single-release resource cannot be released twice. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLinkBase + "AA1005.md");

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

        /// <summary>
        /// AA1004: a resource is used after it was released.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseAfterRelease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule5,
            title: "Use after release",
            messageFormat: "Use after release",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource that has been released cannot be used. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLinkBase + "AA1004.md");
    }
}