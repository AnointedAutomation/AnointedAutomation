// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using AnointedAutomation.Ownership.Analyzers.Rules;
using Microsoft.CodeAnalysis;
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
        /// <summary>
        /// The build property that enables strict mode.
        /// </summary>
        public const string StrictPropertyKey = "build_property.AnointedOwnershipStrict";

        /// <summary>
        /// The rule checkers, one per rule.
        /// </summary>
        private static readonly ImmutableArray<IOwnershipRule> Rules =
            ImmutableArray.Create<IOwnershipRule>(
                new UseAfterMoveRule(),
                new TwoWriteLeasesRule(),
                new DoubleReleaseRule(),
                new WriteThroughReadLeaseRule(),
                new ReleaseDuringLeaseRule());

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(
                OwnershipDescriptors.InvalidConfiguration,
                OwnershipDescriptors.UseAfterMove,
                OwnershipDescriptors.TwoWriteLeases,
                OwnershipDescriptors.DoubleRelease,
                OwnershipDescriptors.WriteThroughReadLease,
                OwnershipDescriptors.ReleaseDuringLease);

        /// <summary>
        /// Initializes the analyzer: resolves the ownership symbols once per compilation and registers
        /// the operation block action only when Owner`1 is present.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                OwnershipSymbols symbols = new OwnershipSymbols();
                symbols.Resolve(startContext.Compilation);
                if (!symbols.HasOwnerType)
                {
                    return;
                }

                bool strict = ReadStrictOption(startContext.Options, out string? malformedValue);
                if (malformedValue != null)
                {
                    startContext.RegisterCompilationEndAction(endContext =>
                    {
                        endContext.ReportDiagnostic(Diagnostic.Create(
                            OwnershipDescriptors.InvalidConfiguration,
                            Location.None,
                            string.Format(
                                System.Globalization.CultureInfo.InvariantCulture,
                                "{0} has the value '{1}'; use true or false.",
                                StrictPropertyKey,
                                malformedValue)));
                    });
                }

                startContext.RegisterOperationBlockAction(blockContext => CheckOwnership(blockContext, symbols, strict));
            });
        }

        private static void CheckOwnership(OperationBlockAnalysisContext context, OwnershipSymbols symbols, bool strict)
        {
            var allUses = new List<OwnershipUse>();
            OwnershipFlowResult? lastResult = null;

            foreach (var block in context.OperationBlocks)
            {
                ControlFlowGraph cfg = context.GetControlFlowGraph(block);
                lastResult = OwnershipFlowAnalysis.Run(cfg, symbols, strict);
                if (lastResult != null)
                {
                    allUses.AddRange(lastResult.Uses);
                }
            }

            var result = lastResult!;

            foreach (IOwnershipRule rule in Rules)
            {
                rule.Check(result, context);
            }
        }

        private static bool ReadStrictOption(AnalyzerOptions options, out string? malformedValue)
        {
            malformedValue = null;
            if (!options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(StrictPropertyKey, out string? value))
            {
                return false;
            }
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            malformedValue = value;
            return false;
        }
    }
}