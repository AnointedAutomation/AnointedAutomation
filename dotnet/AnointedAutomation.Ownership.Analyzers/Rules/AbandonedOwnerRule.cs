// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1008: abandoned owner at exit rule checker.
    /// </summary>
    internal sealed class AbandonedOwnerRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for an owned resource that is still live at exit.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            OwnershipState exit = result.ExitState;
            foreach (ResourceFacts facts in exit.Resources.Values)
            {
                if (!facts.Owned)
                {
                    continue;
                }

                if (!facts.Flags.HasFlag(OwnerStates.Live))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.AbandonedOwner, facts.Location));
            }
        }
    }
}