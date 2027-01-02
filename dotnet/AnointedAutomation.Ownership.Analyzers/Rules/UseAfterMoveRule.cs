// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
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
            HashSet<Location> reportedLocations = new HashSet<Location>();
            foreach (OwnershipUse use in result.Uses)
            {
                if (reportedLocations.Contains(use.Location))
                {
                    continue;
                }
                reportedLocations.Add(use.Location);

                string suffix = use.Uncertain ? " on some path" : string.Empty;
                Diagnostic diagnostic = Diagnostic.Create(
                    OwnershipDescriptors.UseAfterMove,
                    use.Location,
                    suffix);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }
}
