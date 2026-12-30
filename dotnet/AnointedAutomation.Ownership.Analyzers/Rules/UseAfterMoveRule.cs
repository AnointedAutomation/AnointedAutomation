// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1001: use after move rule checker.
    /// </summary>
    internal sealed class UseAfterMoveRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for use after move.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            // Check each operation for use after move
            foreach (IOperation operation in context.OperationBlocks)
            {
                ResourceFacts? stateBefore = result.StateBefore(operation);
                if (stateBefore != null && stateBefore.Flags.HasFlag(OwnerStates.Moved))
                {
                    // Report diagnostic at the operation
                    Diagnostic diagnostic = Diagnostic.Create(
                        OwnershipAnalyzer.Rule2,
                        operation.Syntax.GetLocation(),
                        "Use after move");

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }
}