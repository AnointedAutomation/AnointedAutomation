// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0022 analyzer.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MethodLengthAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>Max lines key.</summary>
        public const string MaxLinesKey = "aa0022.max_lines";

        /// <summary>Default max lines.</summary>
        public const int DefaultMaxLines = 80;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0022.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule22,
            title: "Method too long",
            messageFormat: "'{0}' has {1} lines of code; the maximum is {2}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Method too long.",
            helpLinkUri: HelpLink);

        /// <summary>Supported diagnostics.</summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>Initialize.</summary>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(nodeContext =>
                {
                    reader.GetInt(nodeContext.Node.SyntaxTree, MaxLinesKey, DefaultMaxLines, (1, 1000));
                }, SyntaxKind.MethodDeclaration);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }
    }
}
