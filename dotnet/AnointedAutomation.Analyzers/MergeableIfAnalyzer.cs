// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0028: report a nested if that can be merged with its outer if. When the outer if has no else and its only
    /// statement is an inner if with no else, the two conditions can be joined with &amp;&amp;.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MergeableIfAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0028.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule28,
            title: "Merge nested if statements",
            messageFormat: "Merge this if with the nested if using &&",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An if whose only statement is another if (and neither has an else) can be merged into one condition with &&.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the if-statement analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.IfStatement);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            IfStatementSyntax outerIf = (IfStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(outerIf.SyntaxTree))
            {
                return;
            }

            if (outerIf.Else != null)
            {
                return;
            }

            IfStatementSyntax? innerIf = GetSingleInnerIf(outerIf.Statement);
            if (innerIf == null)
            {
                return;
            }

            if (innerIf.Else != null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, outerIf.IfKeyword.GetLocation()));
        }

        private static IfStatementSyntax? GetSingleInnerIf(StatementSyntax statement)
        {
            if (statement is IfStatementSyntax direct)
            {
                return direct;
            }

            if (statement is BlockSyntax block)
            {
                if (block.Statements.Count != 1)
                {
                    return null;
                }

                if (HasComment(block))
                {
                    return null;
                }

                if (block.Statements[0] is IfStatementSyntax nested)
                {
                    return nested;
                }
            }

            return null;
        }

        private static bool HasComment(BlockSyntax block)
        {
            foreach (SyntaxTrivia trivia in block.DescendantTrivia(descendIntoTrivia: true))
            {
                SyntaxKind kind = trivia.Kind();
                if (kind == SyntaxKind.SingleLineCommentTrivia
                    || kind == SyntaxKind.MultiLineCommentTrivia
                    || kind == SyntaxKind.SingleLineDocumentationCommentTrivia
                    || kind == SyntaxKind.MultiLineDocumentationCommentTrivia)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
