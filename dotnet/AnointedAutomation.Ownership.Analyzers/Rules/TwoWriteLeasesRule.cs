// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1002: two write leases on the same resource.
    /// </summary>
    internal sealed class TwoWriteLeasesRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for two write leases.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnershipUse use in result.Uses)
            {
                string suffix = use.Uncertain ? " on some path" : string.Empty;
                Diagnostic diagnostic = Diagnostic.Create(
                    OwnershipDescriptors.TwoWriteLeases,
                    use.Location,
                    suffix);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }
}