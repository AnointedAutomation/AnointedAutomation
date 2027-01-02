// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0027: report an empty block that should contain code. An empty block in a control statement or as a standalone
    /// nested block is usually a missing implementation. Catch blocks are not reported (AA0006 owns them).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class EmptyBlockAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0027.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule27,
            title: "Empty block",
            messageFormat: "Empty block. Remove it or add the missing code.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An empty block in a control statement or as a standalone nested block is usually missing code. Remove it or add the missing code. Method, accessor, lambda, local function and catch bodies are not reported.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the block node analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.Block);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            BlockSyntax block = (BlockSyntax)context.Node;
            if (GeneratedCode.IsGenerated(block.SyntaxTree))
            {
                return;
            }

            if (block.Statements.Count > 0)
            {
                return;
            }

            if (HasComment(block))
            {
                return;
            }

            if (!IsReportedParent(block.Parent))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, block.OpenBraceToken.GetLocation()));
        }

        private static bool HasComment(BlockSyntax block)
        {
            SyntaxTrivia[] triviaList = System.Linq.Enumerable.ToArray(block.DescendantTrivia(descendIntoTrivia: true));
            for (int i = 0; i < triviaList.Length; i++)
            {
                if (IsComment(triviaList[i].Kind()))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsComment(SyntaxKind kind)
        {
            return kind == SyntaxKind.SingleLineCommentTrivia
                || kind == SyntaxKind.MultiLineCommentTrivia
                || kind == SyntaxKind.SingleLineDocumentationCommentTrivia
                || kind == SyntaxKind.MultiLineDocumentationCommentTrivia;
        }

        private static bool IsReportedParent(SyntaxNode? parent)
        {
            if (parent == null)
            {
                return false;
            }

            return IsControlOrNestedBlock(parent.Kind());
        }

        private static bool IsControlOrNestedBlock(SyntaxKind kind)
        {
            return IsBranchOrLoop(kind) || IsGuardOrTry(kind);
        }

        private static bool IsBranchOrLoop(SyntaxKind kind)
        {
            return kind == SyntaxKind.IfStatement
                || kind == SyntaxKind.ElseClause
                || kind == SyntaxKind.ForStatement
                || kind == SyntaxKind.ForEachStatement
                || kind == SyntaxKind.ForEachVariableStatement
                || kind == SyntaxKind.WhileStatement
                || kind == SyntaxKind.DoStatement
                || kind == SyntaxKind.Block;
        }

        private static bool IsGuardOrTry(SyntaxKind kind)
        {
            return kind == SyntaxKind.UsingStatement
                || kind == SyntaxKind.LockStatement
                || kind == SyntaxKind.FixedStatement
                || kind == SyntaxKind.CheckedStatement
                || kind == SyntaxKind.UncheckedStatement
                || kind == SyntaxKind.TryStatement
                || kind == SyntaxKind.FinallyClause;
        }
    }
}
