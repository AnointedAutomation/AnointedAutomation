// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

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
        /// Reports every owner use whose state before the use includes Moved.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnerUseSite site in result.Uses)
            {
                if ((site.StateBefore & OwnerStates.Moved) == OwnerStates.Moved)
                {
                    context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.UseAfterMove, site.Operation.Syntax.GetLocation()));
                }
            }
        }
    }
}
