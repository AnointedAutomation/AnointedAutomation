// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using System;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1002: two write leases on the same resource.
    /// </summary>
    internal sealed class ExclusiveWriteRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for a second write lease.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnershipLeaseConflict conflict in result.LeaseConflicts)
            {
                if (!string.Equals(conflict.DiagnosticId, OwnershipDescriptors.TwoWriteLeases.Id, StringComparison.Ordinal))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.TwoWriteLeases, conflict.Location));
            }
        }
    }
}
