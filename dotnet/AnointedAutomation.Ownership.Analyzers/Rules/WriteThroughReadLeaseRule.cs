// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1010: write through a read lease.
    /// </summary>
    internal sealed class WriteThroughReadLeaseRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for writes through a read lease.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (ReadLeaseWrite write in result.ReadLeaseWrites)
            {
                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.WriteThroughReadLease, write.Location));
            }
        }
    }
}
