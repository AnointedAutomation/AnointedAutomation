// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Ownership.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// Interface for an ownership rule checker.
    /// </summary>
    internal interface IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result against this rule.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context);
    }
}