// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
#pragma warning disable CA1502
#pragma warning disable CS1591
#pragma warning disable CA1506
#pragma warning disable S3776
#pragma warning disable S1871
#pragma warning disable S3267

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0021: control-flow nesting depth.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NestingDepthAnalyzer : DiagnosticAnalyzer
    {
        public const string MaxDepthKey = "aa0021.max_depth";
        public const int DefaultMaxDepth = 3;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0021.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule21,
            title: "Control flow nesting depth too high",
            messageFormat: "Control flow nested {0} deep; the maximum is {1}. Extract a method or invert a condition.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Control flow nesting depth too high.",
            helpLinkUri: HelpLink);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
#pragma warning disable RS1013
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(nodeContext => Analyze(nodeContext, reader),
                    SyntaxKind.MethodDeclaration,
                    SyntaxKind.ConstructorDeclaration,
                    SyntaxKind.DestructorDeclaration,
                    SyntaxKind.OperatorDeclaration,
                    SyntaxKind.ConversionOperatorDeclaration,
                    SyntaxKind.PropertyDeclaration,
                    SyntaxKind.IndexerDeclaration,
                    SyntaxKind.EventDeclaration,
                    SyntaxKind.GetAccessorDeclaration,
                    SyntaxKind.SetAccessorDeclaration,
                    SyntaxKind.AddAccessorDeclaration,
                    SyntaxKind.RemoveAccessorDeclaration,
                    SyntaxKind.UnknownAccessorDeclaration,
                    SyntaxKind.LocalFunctionStatement);
                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }
#pragma warning restore RS1013

        private static void Analyze(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            SyntaxTree tree = context.Node.SyntaxTree;
            int max = reader.GetInt(tree, MaxDepthKey, DefaultMaxDepth, (0, 100));

            if (context.Node is PropertyDeclarationSyntax property)
            {
                if (property.ExpressionBody != null)
                {
                    Walk(property.ExpressionBody.Expression, 0, false, context, max);
                }
                else if (property.AccessorList != null)
                {
                    foreach (AccessorDeclarationSyntax accessor in property.AccessorList.Accessors)
                    {
                        SyntaxNode? body = AccessorBody(accessor);
                        if (body == null)
                        {
                            continue;
                        }

                        Walk(body, 0, false, context, max);
                    }
                }

                return;
            }

            if (context.Node is IndexerDeclarationSyntax indexer)
            {
                if (indexer.ExpressionBody != null)
                {
                    Walk(indexer.ExpressionBody.Expression, 0, false, context, max);
                }
                else if (indexer.AccessorList != null)
                {
                    foreach (AccessorDeclarationSyntax accessor in indexer.AccessorList.Accessors)
                    {
                        SyntaxNode? body = AccessorBody(accessor);
                        if (body == null)
                        {
                            continue;
                        }

                        Walk(body, 0, false, context, max);
                    }
                }

                return;
            }

            if (context.Node is EventDeclarationSyntax ev && ev.AccessorList != null)
            {
                foreach (AccessorDeclarationSyntax accessor in ev.AccessorList.Accessors)
                {
                    SyntaxNode? body = AccessorBody(accessor);
                    if (body == null)
                    {
                        continue;
                    }

                    Walk(body, 0, false, context, max);
                }

                return;
            }

            if (context.Node is LocalFunctionStatementSyntax localFunction)
            {
                SyntaxNode? body = LocalFunctionBody(localFunction);
                if (body != null)
                {
                    Walk(body, 0, false, context, max);
                }

                return;
            }

            SyntaxNode? nodeBody = GetBody(context.Node);
            if (nodeBody == null)
            {
                return;
            }

            Walk(nodeBody, 0, false, context, max);
        }

        private static SyntaxNode? GetBody(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    if (method.Body != null)
                    {
                        return method.Body;
                    }
                    if (method.ExpressionBody != null)
                    {
                        return method.ExpressionBody.Expression;
                    }
                    return null;
                case ConstructorDeclarationSyntax constructor:
                    if (constructor.Body != null)
                    {
                        return constructor.Body;
                    }
                    if (constructor.ExpressionBody != null)
                    {
                        return constructor.ExpressionBody.Expression;
                    }
                    return null;
                case DestructorDeclarationSyntax destructor:
                    return destructor.Body;
                case OperatorDeclarationSyntax op:
                    if (op.Body != null)
                    {
                        return op.Body;
                    }
                    if (op.ExpressionBody != null)
                    {
                        return op.ExpressionBody.Expression;
                    }
                    return null;
                case ConversionOperatorDeclarationSyntax conversion:
                    if (conversion.Body != null)
                    {
                        return conversion.Body;
                    }
                    if (conversion.ExpressionBody != null)
                    {
                        return conversion.ExpressionBody.Expression;
                    }
                    return null;
                case AccessorDeclarationSyntax accessor:
                    if (accessor.Body != null)
                    {
                        return accessor.Body;
                    }
                    if (accessor.ExpressionBody != null)
                    {
                        return accessor.ExpressionBody.Expression;
                    }
                    return null;
                default:
                    return null;
            }
        }

        private static void Walk(SyntaxNode node, int parentDepth, bool skip, SyntaxNodeAnalysisContext context, int max)
        {
            if (node == null)
            {
                return;
            }

            switch (node.Kind())
            {
                case SyntaxKind.IfStatement:
                    {
                        IfStatementSyntax ifStatement = (IfStatementSyntax)node;
                        bool isElseIf = ifStatement.Parent is ElseClauseSyntax;
                        int depth = isElseIf ? parentDepth : parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, ifStatement.IfKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (ifStatement.Condition != null)
                        {
                            Walk(ifStatement.Condition, parentDepth, childSkip, context, max);
                        }

                        if (ifStatement.Statement != null)
                        {
                            Walk(ifStatement.Statement, depth, childSkip, context, max);
                        }

                        if (ifStatement.Else != null && ifStatement.Else.Statement != null)
                        {
                            Walk(ifStatement.Else.Statement, depth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.SwitchStatement:
                    {
                        SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, switchStatement.SwitchKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (switchStatement.Expression != null)
                        {
                            Walk(switchStatement.Expression, parentDepth, childSkip, context, max);
                        }

                        foreach (SwitchSectionSyntax section in switchStatement.Sections)
                        {
                            foreach (StatementSyntax statement in section.Statements)
                            {
                                Walk(statement, depth, childSkip, context, max);
                            }
                        }

                        return;
                    }
                case SyntaxKind.ForStatement:
                    {
                        ForStatementSyntax forStatement = (ForStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, forStatement.ForKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (forStatement.Declaration != null)
                        {
                            Walk(forStatement.Declaration, parentDepth, childSkip, context, max);
                        }

                        if (forStatement.Condition != null)
                        {
                            Walk(forStatement.Condition, parentDepth, childSkip, context, max);
                        }

                        foreach (ExpressionSyntax increment in forStatement.Incrementors)
                        {
                            Walk(increment, parentDepth, childSkip, context, max);
                        }

                        if (forStatement.Statement != null)
                        {
                            Walk(forStatement.Statement, depth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.ForEachStatement:
                    {
                        ForEachStatementSyntax forEachStatement = (ForEachStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, forEachStatement.ForEachKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (forEachStatement.Expression != null)
                        {
                            Walk(forEachStatement.Expression, parentDepth, childSkip, context, max);
                        }

                        if (forEachStatement.Statement != null)
                        {
                            Walk(forEachStatement.Statement, depth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.WhileStatement:
                    {
                        WhileStatementSyntax whileStatement = (WhileStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, whileStatement.WhileKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (whileStatement.Condition != null)
                        {
                            Walk(whileStatement.Condition, parentDepth, childSkip, context, max);
                        }

                        if (whileStatement.Statement != null)
                        {
                            Walk(whileStatement.Statement, depth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.DoStatement:
                    {
                        DoStatementSyntax doStatement = (DoStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, doStatement.DoKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (doStatement.Statement != null)
                        {
                            Walk(doStatement.Statement, depth, childSkip, context, max);
                        }

                        if (doStatement.Condition != null)
                        {
                            Walk(doStatement.Condition, parentDepth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.TryStatement:
                    {
                        TryStatementSyntax tryStatement = (TryStatementSyntax)node;
                        int depth = parentDepth + 1;
                        bool exceeded = !skip && depth > max;
                        if (exceeded)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(Rule, tryStatement.TryKeyword.GetLocation(), depth, max));
                        }

                        bool childSkip = skip || exceeded;
                        if (tryStatement.Block != null)
                        {
                            Walk(tryStatement.Block, depth, childSkip, context, max);
                        }

                        foreach (BlockSyntax? block in tryStatement.Catches.Select(catchClause => catchClause.Block))
                        {
                            if (block != null)
                            {
                                Walk(block, depth, childSkip, context, max);
                            }
                        }

                        if (tryStatement.Finally != null && tryStatement.Finally.Block != null)
                        {
                            Walk(tryStatement.Finally.Block, depth, childSkip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.SimpleLambdaExpression:
                case SyntaxKind.ParenthesizedLambdaExpression:
                case SyntaxKind.AnonymousMethodExpression:
                    {
                        LambdaExpressionSyntax lambda = (LambdaExpressionSyntax)node;
                        SyntaxNode? body = lambda.Body;
                        if (body != null)
                        {
                            Walk(body, 0, skip, context, max);
                        }

                        return;
                    }
                case SyntaxKind.LocalFunctionStatement:
                    {
                        LocalFunctionStatementSyntax localFunction = (LocalFunctionStatementSyntax)node;
                        SyntaxNode? body = LocalFunctionBody(localFunction);
                        if (body != null)
                        {
                            Walk(body, 0, skip, context, max);
                        }

                        return;
                    }
                default:
                    {
                        foreach (SyntaxNode child in node.ChildNodes())
                        {
                            Walk(child, parentDepth, skip, context, max);
                        }

                        return;
                    }
            }
        }

        private static SyntaxNode? AccessorBody(AccessorDeclarationSyntax accessor)
        {
            if (accessor.Body != null)
            {
                return accessor.Body;
            }

            if (accessor.ExpressionBody != null)
            {
                return accessor.ExpressionBody.Expression;
            }

            return null;
        }

        private static SyntaxNode? LocalFunctionBody(LocalFunctionStatementSyntax localFunction)
        {
            if (localFunction.Body != null)
            {
                return localFunction.Body;
            }

            if (localFunction.ExpressionBody != null)
            {
                return localFunction.ExpressionBody.Expression;
            }

            return null;
        }
    }
}
