// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0024: report a branch whose statement duplicates an earlier branch in the same construct: an if/else if/else
    /// chain, a switch statement section, a switch expression arm or the two arms of a conditional. It replaces the
    /// SonarAnalyzer S1871 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IdenticalBranchAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0024.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule24,
            title: "Identical branch",
            messageFormat: "This branch is identical to the branch on line {0}. Merge the conditions.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "In an if/else if/else chain, a switch statement, a switch expression or a conditional expression, two branches are identical when their statements or expressions are equivalent (trivia ignored). For switch sections, the trailing break; is excluded and at least one other statement must remain. Switch expression discard arms (_) never match. Every later branch is reported on its first token (the else keyword, the case label, the arm or the ?): merge the conditions. A chain whose every branch is a single throw or return of a literal is still reported. Generated code is skipped.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule. It has no options, so there is no AA9000 descriptor.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the outermost if of each chain (an else-if is the statement of an ElseClause and is handled by its
        /// chain root), switch statements, switch expressions and conditional expressions.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeIfStatement, SyntaxKind.IfStatement);
            context.RegisterSyntaxNodeAction(AnalyzeSwitchStatement, SyntaxKind.SwitchStatement);
            context.RegisterSyntaxNodeAction(AnalyzeSwitchExpression, SyntaxKind.SwitchExpression);
            context.RegisterSyntaxNodeAction(AnalyzeConditionalExpression, SyntaxKind.ConditionalExpression);
        }

        private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context)
        {
            IfStatementSyntax ifStatement = (IfStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(ifStatement.SyntaxTree))
            {
                return;
            }

            // Only the outermost if of a chain runs this action: an else-if is the statement of an ElseClause.
            if (ifStatement.Parent is ElseClauseSyntax && ((ElseClauseSyntax)ifStatement.Parent).Statement == ifStatement)
            {
                return;
            }

            List<(StatementSyntax statement, SyntaxToken introducer)> branches = new()
            {
                (ifStatement.Statement, ifStatement.IfKeyword)
            };

            IfStatementSyntax current = ifStatement;
            while (current.Else != null)
            {
                ElseClauseSyntax elseClause = current.Else;
                if (elseClause.Statement is IfStatementSyntax nextIf)
                {
                    branches.Add((nextIf.Statement, elseClause.ElseKeyword));
                    current = nextIf;
                }
                else
                {
                    branches.Add((elseClause.Statement, elseClause.ElseKeyword));
                    break;
                }
            }

            for (int i = 1; i < branches.Count; i++)
            {
                StatementSyntax later = branches[i].statement;
                for (int j = 0; j < i; j++)
                {
                    if (SyntaxFactory.AreEquivalent(later, branches[j].statement, topLevel: false))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Rule, branches[i].introducer.GetLocation(), LineOf(branches[j].introducer.GetLocation())));
                        break;
                    }
                }
            }
        }

        private static void AnalyzeSwitchStatement(SyntaxNodeAnalysisContext context)
        {
            SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(switchStatement.SyntaxTree))
            {
                return;
            }

            for (int i = 1; i < switchStatement.Sections.Count; i++)
            {
                SwitchSectionSyntax section = switchStatement.Sections[i];
                int count = NonBreakStatementCount(section);
                if (count == 0)
                {
                    continue;
                }

                for (int j = 0; j < i; j++)
                {
                    SwitchSectionSyntax earlier = switchStatement.Sections[j];
                    if (NonBreakStatementCount(earlier) != count)
                    {
                        continue;
                    }

                    if (SectionStatementsAreEquivalent(section, earlier, count))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Rule, section.Labels[0].Keyword.GetLocation(), LineOf(earlier.Labels[0].Keyword.GetLocation())));
                        break;
                    }
                }
            }
        }

        private static void AnalyzeSwitchExpression(SyntaxNodeAnalysisContext context)
        {
            SwitchExpressionSyntax switchExpression = (SwitchExpressionSyntax)context.Node;
            if (GeneratedCode.IsGenerated(switchExpression.SyntaxTree))
            {
                return;
            }

            for (int i = 1; i < switchExpression.Arms.Count; i++)
            {
                SwitchExpressionArmSyntax arm = switchExpression.Arms[i];
                if (arm.Pattern is DiscardPatternSyntax)
                {
                    continue;
                }

                for (int j = 0; j < i; j++)
                {
                    SwitchExpressionArmSyntax earlier = switchExpression.Arms[j];
                    if (earlier.Pattern is DiscardPatternSyntax)
                    {
                        continue;
                    }

                    if (SyntaxFactory.AreEquivalent(arm.Expression, earlier.Expression, topLevel: false))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Rule, arm.Pattern.GetLocation(), LineOf(earlier.Pattern.GetLocation())));
                        break;
                    }
                }
            }
        }

        private static void AnalyzeConditionalExpression(SyntaxNodeAnalysisContext context)
        {
            ConditionalExpressionSyntax conditional = (ConditionalExpressionSyntax)context.Node;
            if (GeneratedCode.IsGenerated(conditional.SyntaxTree))
            {
                return;
            }

            if (SyntaxFactory.AreEquivalent(conditional.WhenTrue, conditional.WhenFalse, topLevel: false))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, conditional.QuestionToken.GetLocation(), LineOf(conditional.WhenTrue.GetLocation())));
            }
        }

        private static int NonBreakStatementCount(SwitchSectionSyntax section)
        {
            int count = section.Statements.Count;
            if (count > 0 && section.Statements[count - 1] is BreakStatementSyntax)
            {
                count--;
            }

            return count;
        }

        private static bool SectionStatementsAreEquivalent(SwitchSectionSyntax section, SwitchSectionSyntax earlier, int count)
        {
            for (int k = 0; k < count; k++)
            {
                if (!SyntaxFactory.AreEquivalent(section.Statements[k], earlier.Statements[k], topLevel: false))
                {
                    return false;
                }
            }

            return true;
        }

        private static int LineOf(Location location)
        {
            return location.GetLineSpan().StartLinePosition.Line + 1;
        }
    }
}
