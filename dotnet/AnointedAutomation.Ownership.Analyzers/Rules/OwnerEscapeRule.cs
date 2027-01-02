// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1007: unauthorized ownership escape through an unannotated metadata call in strict mode.
    /// </summary>
    internal sealed class OwnerEscapeRule : IOwnershipRule
    {
        /// <summary>
        /// Reports every strict-mode call to an unannotated metadata method that receives an owner.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            if (!result.IsStrict)
            {
                return;
            }

            foreach (MetadataCallSite call in result.MetadataCalls)
            {
                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.OwnerEscape, call.Operation.Syntax.GetLocation()));
            }
        }
    }
}
