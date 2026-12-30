// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules;

/// <summary>
/// Rule checker for AA1005: Double release.
/// Reports when a resource is released twice.
/// </summary>
internal sealed class DoubleReleaseRule : IOwnershipRule
{
    /// <summary>Descriptor for AA1005 double release.</summary>
    public static DiagnosticDescriptor Descriptor { get; } = new(
        id: "AA1005",
        title: "Double release",
        messageFormat: "Resource was released twice.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "A resource was disposed more than once.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1005.md");

    public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
    {
        // AA1005: Double release - a resource was released more than once
        // Per precedence: a Dispose() on a resource whose flags contain Released reports AA1005 only;
        // any other use with Released reports AA1004 only
        if (result.State == OwnershipState.Released)
        {
            // If there was a prior release (state is Released), this is AA1005 (double release)
            // The simpler case: if we end up in Released state from the flow analysis, it's a double release
            context.Report(Descriptor, context.Node.GetLocation(), "Resource released twice");
        }
    }
}