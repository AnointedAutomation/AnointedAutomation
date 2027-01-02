// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules;

/// <summary>
/// Rule checker for AA1008: Abandoned owner at exit.
/// Reports when an owned resource is not disposed at method exit.
/// </summary>
internal sealed class AbandonedOwnerRule : IOwnershipRule
{
    /// <summary>Descriptor for AA1008 abandoned owner at exit.</summary>
    public static DiagnosticDescriptor Descriptor { get; } = new(
        id: "AA1008",
        title: "Abandoned owner at exit",
        messageFormat: "Owned resource abandoned at method exit.",
        category: "AnointedAutomation.Ownership",
        defaultSeverity: WarningLevel.Warning,
        description: "An owned resource was not disposed at method exit, and using is not applicable.",
        helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1008.md");

    public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
    {
        // AA1008: Abandoned owner at exit - resource with Owned == true whose flags contain Live
        // is reported at the creating operation or parameter declaration.
        // Accepted: using (Released), transfer to [TransfersOwnership] parameter (Moved),
        // return x from [ReturnsOwnership] method (marked Moved at return).
        // If resource is still Live at method exit without being disposed or moved, report AA1008.

        // Report if the resource is still Live at method exit (abandoned owner)
        if (result.State == OwnershipState.Live)
        {
            context.Report(Descriptor, context.Node.GetLocation(), "Owned resource abandoned at method exit");
        }
    }
}