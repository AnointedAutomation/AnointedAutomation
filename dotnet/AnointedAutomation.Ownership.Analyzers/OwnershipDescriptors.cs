// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

# pragma warning disable AA0012 // Alphabetize fields within each group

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
            helpLinkUri: HelpLinkBase + "AA1001.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1002: two write leases on the same resource.
        /// </summary>
        internal static readonly DiagnosticDescriptor TwoWriteLeases = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule3,
            title: "Two write leases",
            messageFormat: "Two write leases{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource has two write leases active simultaneously.",
            helpLinkUri: HelpLinkBase + "AA1002.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1003: read and write overlap on the same resource.
        /// </summary>
        internal static readonly DiagnosticDescriptor DoubleRelease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule4,
            title: "Double release",
            messageFormat: "Double release{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource has both a read and write operation overlapping on the same resource.",
            helpLinkUri: HelpLinkBase + "AA1003.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1010: write through a read lease.
        /// </summary>
        internal static readonly DiagnosticDescriptor WriteThroughReadLease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule11,
            title: "Write through read lease",
            messageFormat: "Write through read lease{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource is written through a read lease that is still live.",
            helpLinkUri: HelpLinkBase + "AA1010.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        /// <summary>
        /// AA1014: owner released or moved while a lease is live.
        /// </summary>
        internal static readonly DiagnosticDescriptor ReleaseDuringLease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule15,
            title: "Release during lease",
            messageFormat: "Release during lease{0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The owner was released or moved while a lease is still live.",
            helpLinkUri: HelpLinkBase + "AA1014.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd);
    }
}
