// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0006: report an empty catch block, the worst form of the catch rule. Default severity is Error because there
    /// is never a reason to swallow an exception with no trace.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class EmptyCatchAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The exception types a catch may swallow. A <c>;</c> separated list of fully qualified type names; empty by
        /// default.
        /// </summary>
        public const string IgnoredExceptionTypesKey = "aa0006.ignored_exception_types";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0006.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule6,
            title: "No empty catch",
            messageFormat: "Do not swallow an exception with an empty catch",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An empty catch removes every trace of the failure. Log it (AA0005), assert on it, or let it propagate.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the catch clause. Syntax is exact for emptiness and cheaper than an operation tree.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => Analyze(nodeContext, reader),
                    SyntaxKind.CatchClause);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Analyze(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            CatchClauseSyntax clause = (CatchClauseSyntax)context.Node;
            if (GeneratedCode.IsGenerated(clause.SyntaxTree))
            {
                return;
            }

            if (!CatchClauses.IsEmpty(clause))
            {
                return;
            }

            if (IsIgnored(clause, context, reader))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, clause.CatchKeyword.GetLocation()));
        }

        private static bool IsIgnored(CatchClauseSyntax clause, SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            ImmutableArray<string> ignored = reader.GetStringList(clause.SyntaxTree, IgnoredExceptionTypesKey);
            if (ignored.IsEmpty)
            {
                return false;
            }

            string caughtType = "System.Exception";
            if (clause.Declaration != null && clause.Declaration.Type != null)
            {
                ITypeSymbol? type = context.SemanticModel.GetTypeInfo(clause.Declaration.Type).Type;
                if (type != null)
                {
                    caughtType = WithoutGlobalPrefix(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                }
            }

            foreach (string entry in ignored)
            {
                if (string.Equals(entry, caughtType, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string WithoutGlobalPrefix(string name)
        {
            const string Prefix = "global::";
            if (name.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return name.Substring(Prefix.Length);
            }

            return name;
        }
    }
}
