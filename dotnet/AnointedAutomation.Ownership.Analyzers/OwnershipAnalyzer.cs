// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using AnointedAutomation.Ownership.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// AA10xx ownership borrow checking. Runs the shared <see cref="OwnershipFlowAnalysis"/> once per method body and
    /// hands the result to one internal rule checker per rule. There is one analyzer and one flow pass: new rules add
    /// a checker class and register it in <see cref="Rules"/>.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OwnershipAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The rule checkers run against each method body's shared flow result, in order.
        /// </summary>
        internal static readonly ImmutableArray<IOwnershipRule> Rules = ImmutableArray.Create<IOwnershipRule>(
            LeaseAcrossSuspensionRule.Instance);

        /// <summary>
        /// The descriptors every rule in this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            Rules.Select(static rule => rule.Descriptor).ToImmutableArray();

        /// <summary>
        /// Runs the shared flow engine once per method body and hands the result to each rule checker.
        /// </summary>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationBlockAction(AnalyzeMethodBody);
        }

        private static void AnalyzeMethodBody(OperationBlockAnalysisContext context)
        {
            foreach (IOperation operation in context.OperationBlocks)
            {
                IBlockOperation? block = operation as IBlockOperation;
                if (block == null && operation is IMethodBodyOperation methodBody)
                {
                    block = methodBody.BlockBody;
                }

                if (block == null)
                {
                    continue;
                }

                OwnershipFlowResult result = OwnershipFlowAnalysis.Analyze(block);

                foreach (IOwnershipRule rule in Rules)
                {
                    rule.Check(result, context);
                }
            }
        }
    }
}
