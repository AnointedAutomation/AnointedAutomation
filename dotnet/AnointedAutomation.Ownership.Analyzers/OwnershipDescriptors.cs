// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Rule descriptors for the ownership analyzers.
    /// </summary>
    internal static class OwnershipDescriptors
    {
        internal const string AbandonedOwnerHelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1008.md";
        internal const string DoubleReleaseHelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1005.md";
        internal const string UseAfterMoveHelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1001.md";
        internal const string UseAfterReleaseHelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1004.md";

        /// <summary>AA1008: Abandoned owner at exit</summary>
        public static readonly DiagnosticDescriptor AbandonedOwner = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.AbandonedOwner,
            title: "Abandoned owner at exit",
            messageFormat: "Owned resource abandoned at method exit",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An owned resource was not disposed at method exit, and using is not applicable.",
            helpLinkUri: AbandonedOwnerHelpLink);

        /// <summary>AA1005: Double release</summary>
        public static readonly DiagnosticDescriptor DoubleRelease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.DoubleRelease,
            title: "Double release",
            messageFormat: "Resource was released twice",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource was disposed more than once.",
            helpLinkUri: DoubleReleaseHelpLink);

        /// <summary>AA1001: Use after move</summary>
        public static readonly DiagnosticDescriptor UseAfterMove = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.UseAfterMove,
            title: "Use after move",
            messageFormat: "Resource was used after it was moved",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource was accessed after it was moved.",
            helpLinkUri: UseAfterMoveHelpLink);

        /// <summary>AA1004: Use after release</summary>
        public static readonly DiagnosticDescriptor UseAfterRelease = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.UseAfterRelease,
            title: "Use after release",
            messageFormat: "Resource was used after it was released",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource was accessed after it was released via Dispose or end of using block.",
            helpLinkUri: UseAfterReleaseHelpLink);
    }
}
