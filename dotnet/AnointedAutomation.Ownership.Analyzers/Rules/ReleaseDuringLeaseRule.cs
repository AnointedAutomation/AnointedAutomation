// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1014: release during lease rule checker.
    /// </summary>
    internal sealed class ReleaseDuringLeaseRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for a release while a lease is live.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnershipLeaseViolation violation in result.LeaseViolations)
            {
                Diagnostic diagnostic = Diagnostic.Create(
                    OwnershipDescriptors.ReleaseDuringLease,
                    violation.Location);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }
}