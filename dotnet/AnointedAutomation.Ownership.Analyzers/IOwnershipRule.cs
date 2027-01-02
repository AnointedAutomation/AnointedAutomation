// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// A single ownership rule checked against the shared flow result of one method body. New rules add a checker
    /// class and register it in <see cref="OwnershipAnalyzer.Rules"/>; they never add a second analyzer or a second
    /// flow pass.
    /// </summary>
    internal interface IOwnershipRule
    {
        /// <summary>
        /// The descriptor this rule reports.
        /// </summary>
        DiagnosticDescriptor Descriptor { get; }

        /// <summary>
        /// The diagnostic id this rule reports.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Checks the flow result of one method body and reports diagnostics through <paramref name="context"/>.
        /// </summary>
        /// <param name="result">The shared flow result for the method body.</param>
        /// <param name="context">The operation block analysis context of the method body.</param>
        void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context);
    }
}
