// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers;

/// <summary>
/// Rule descriptors for the ownership analyzers.
/// </summary>
internal static class OwnershipDescriptors
{
    /// <summary>AA1004: Use after release</summary>
    public static readonly DiagnosticDescriptor UseAfterRelease = new(
        id: OwnershipDiagnosticIds.UseAfterRelease,
        title: "Use after release",
        messageFormat: "Resource was used after it was released.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "A resource was accessed after it was released via Dispose or end of using block.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1004.md");

    /// <summary>AA1005: Double release</summary>
    public static readonly DiagnosticDescriptor DoubleRelease = new(
        id: OwnershipDiagnosticIds.DoubleRelease,
        title: "Double release",
        messageFormat: "Resource was released twice.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "A resource was disposed more than once.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1005.md");

    /// <summary>AA1008: Abandoned owner at exit</summary>
    public static readonly DiagnosticDescriptor AbandonedOwner = new(
        id: OwnershipDiagnosticIds.AbandonedOwner,
        title: "Abandoned owner at exit",
        messageFormat: "Owned resource abandoned at method exit.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "An owned resource was not disposed at method exit, and using is not applicable.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1008.md");
}