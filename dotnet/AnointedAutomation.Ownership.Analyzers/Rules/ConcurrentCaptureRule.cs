// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1013: conflicting captures in concurrent operations rule checker.
    /// </summary>
    internal sealed class ConcurrentCaptureRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for conflicting concurrent captures.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (ConflictingCapture capture in result.ConcurrentCaptures)
            {
                Diagnostic diagnostic = Diagnostic.Create(
                    OwnershipDescriptors.ConflictingCapture,
                    capture.Location,
                    capture.Reason);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }
}
