// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using AnointedAutomation.Ownership.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Ownership analyzer that runs the shared flow engine once per method body
    /// and hands the result to one internal rule checker per rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OwnershipAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1001.md";

        /// <summary>
        /// The option that enables strict mode.
        /// </summary>
        public const string StrictKey = "aa1001.strict";

        internal static readonly DiagnosticDescriptor Rule1 = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule1,
            title: "Invalid ownership configuration",
            messageFormat: "Invalid ownership configuration: {0}",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The ownership configuration is invalid.",
            helpLinkUri: HelpLink);

        internal static readonly DiagnosticDescriptor Rule2 = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.Rule2,
            title: "Use after move",
            messageFormat: "Use after move: the resource was moved on some path",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A resource that has been moved cannot be used. The analyzer tracks ownership through branches, loops and finally blocks.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// The rule checkers, one per rule.
        /// </summary>
        private static readonly ImmutableArray<IOwnershipRule> Rules =
            ImmutableArray.Create<IOwnershipRule>(new UseAfterMoveRule());

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule1, Rule2);

        /// <summary>
        /// Initializes the analyzer, registering the operation block action.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationBlockAction(CheckOwnership);
        }

        private static void CheckOwnership(OperationBlockAnalysisContext context)
        {
            // Build the control flow graph
            ControlFlowGraph cfg = context.GetControlFlowGraph(context.OperationBlocks[0]);

            // Resolve ownership symbols for this compilation
            OwnershipSymbols symbols = new OwnershipSymbols();
            symbols.Resolve(context.Compilation);

            // Run the flow analysis
            OwnershipFlowResult result = OwnershipFlowAnalysis.Run(cfg, symbols, false);

            // Hand the result to each rule checker
            foreach (IOwnershipRule rule in Rules)
            {
                rule.Check(result, context);
            }
        }
    }
}