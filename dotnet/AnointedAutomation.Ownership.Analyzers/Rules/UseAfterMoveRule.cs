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
        /// Checks the ownership flow result for use after move.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnershipUse use in result.Uses)
            {
                if (!use.Flags.HasFlag(OwnerStates.Moved))
                {
                    continue;
                }

                if (use.IsDispose && use.Flags.HasFlag(OwnerStates.Released))
                {
                    continue;
                }

                string suffix = use.Flags != OwnerStates.Moved ? " on some path" : string.Empty;
                Diagnostic diagnostic = Diagnostic.Create(
                    OwnershipDescriptors.UseAfterMove,
                    use.Location,
                    suffix);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }
}
