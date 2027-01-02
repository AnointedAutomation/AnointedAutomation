// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1006: borrow escape rule checker.
    /// </summary>
    internal sealed class BorrowEscapeRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for lease-derived values that escape their scope.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (EscapeSite site in result.Escapes)
            {
                if (site.ValueKind != EscapeValueKind.Lease || site.IsCopy)
                {
                    continue;
                }

                if (site.Kind == EscapeSiteKind.MetadataCall && !result.Strict)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.BorrowEscape, site.Location));
            }
        }
    }
}
