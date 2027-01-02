// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules;

/// <summary>
/// Rule checker for AA1004: Use after release.
/// Reports when a resource is used after it was released.
/// </summary>
internal sealed class UseAfterReleaseRule : IOwnershipRule
{
    /// <summary>Descriptor for AA1004 use after release.</summary>
    public static DiagnosticDescriptor Descriptor { get; } = new(
        id: "AA1004",
        title: "Use after release",
        messageFormat: "Resource was used after it was released.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "A resource was accessed after it was released via Dispose or end of using block.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1004.md");

    public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
    {
        // AA1004: Use after release - resource was used after it was released
        // Report only if state is Released and not explicitly moved (per precedence rules)
        if (result.State == OwnershipState.Released && !result.WasExplicitlyMoved)
        {
            // Report at the method location
            context.Report(Descriptor, context.Node.GetLocation(), "Resource used after release");
        }
    }
}