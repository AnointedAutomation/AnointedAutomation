// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using AnointedAutomation.Ownership.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The single ownership analyzer. It runs <see cref="OwnershipFlowAnalysis"/> once per method body and hands the
    /// result to each rule checker in <see cref="Rules"/>; it never adds a second analyzer or a second flow pass.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OwnershipAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The build property that enables strict mode, exposed to the analyzer by the package props file.
        /// </summary>
        public const string StrictKey = "build_property.AnointedOwnershipStrict";

        internal static readonly ImmutableArray<IOwnershipRule> Rules = ImmutableArray.Create<IOwnershipRule>(
            new UseAfterMoveRule(),
            new OwnerEscapeRule());

        /// <summary>
        /// The descriptors every rule in this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(OwnershipDescriptors.InvalidConfiguration, OwnershipDescriptors.UseAfterMove, OwnershipDescriptors.OwnerEscape);

        /// <summary>
        /// Registers the method-body analysis once per compilation.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
            {
                bool strict = false;
                if (start.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(StrictKey, out string? configured)
                    && configured != null)
                {
                    if (bool.TryParse(configured, out bool parsed))
                    {
                        strict = parsed;
                    }
                    else
                    {
                        start.RegisterCompilationEndAction(end =>
                            end.ReportDiagnostic(Diagnostic.Create(OwnershipDescriptors.InvalidConfiguration, Location.None, configured)));
                    }
                }

                OwnershipSymbols symbols = new OwnershipSymbols();
                symbols.Resolve(start.Compilation);
                if (!symbols.HasOwnerType)
                {
                    return;
                }

                start.RegisterOperationBlockAction(blockContext => AnalyzeMethodBody(blockContext, strict));
            });
        }

        private static void AnalyzeMethodBody(OperationBlockAnalysisContext context, bool strict)
        {
            foreach (IOperation operation in context.OperationBlocks)
            {
                IOperation? body = operation;
                if (operation is IMethodBodyOperation methodBody)
                {
                    body = methodBody.BlockBody;
                    if (body == null)
                    {
                        body = methodBody.ExpressionBody;
                    }
                }

                if (body == null)
                {
                    continue;
                }

                OwnershipFlowResult result = OwnershipFlowAnalysis.Analyze(body, strict);
                foreach (IOwnershipRule rule in Rules)
                {
                    rule.Check(result, context);
                }
            }
        }
    }
}
