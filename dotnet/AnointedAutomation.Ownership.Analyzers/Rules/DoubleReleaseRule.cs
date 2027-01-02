// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1005: double release rule checker.
    /// </summary>
    internal sealed class DoubleReleaseRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for double release.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (OwnershipUse use in result.Uses)
            {
                if (!use.IsDispose)
                {
                    continue;
                }

                if (!use.Flags.HasFlag(OwnerStates.Released))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.DoubleRelease, use.Location));
            }
        }
    }
}