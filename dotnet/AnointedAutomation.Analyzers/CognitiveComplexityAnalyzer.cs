// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
#pragma warning disable CA1502
#pragma warning disable CS1591
#pragma warning disable CA1506
#pragma warning disable S3776
#pragma warning disable S3776
#pragma warning disable S3267
#pragma warning disable S1871
#pragma warning disable S3267

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0020: cognitive complexity.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CognitiveComplexityAnalyzer : DiagnosticAnalyzer
    {
        public const string MaxComplexityKey = "aa0020.max_complexity";
        public const int DefaultMaxComplexity = 15;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0020.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule20,
            title: "Cognitive complexity too high",
            messageFormat: "'{0}' has cognitive complexity {1}; the maximum is {2}. Split it into smaller methods.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Cognitive complexity too high.",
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
                    SyntaxKind.CompilationUnit);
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
            int max = reader.GetInt(tree, MaxComplexityKey, DefaultMaxComplexity, (1, 255));

            if (context.Node is PropertyDeclarationSyntax property)
            {
                if (property.ExpressionBody != null)
                {
                    IMethodSymbol? symbol = GetPropertyMethod(property, context);
                    AnalyzeSingle(property.ExpressionBody.Expression, property.Identifier, symbol, context, max);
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

                        IMethodSymbol? symbol = context.SemanticModel.GetDeclaredSymbol(accessor, context.CancellationToken) as IMethodSymbol;
                        AnalyzeSingle(body, accessor.Keyword, symbol, context, max);
                    }
                }

                return;
            }

            if (context.Node is IndexerDeclarationSyntax indexer)
            {
                if (indexer.ExpressionBody != null)
                {
                    IPropertySymbol? propertySymbol = context.SemanticModel.GetDeclaredSymbol(indexer, context.CancellationToken) as IPropertySymbol;
                    AnalyzeSingle(indexer.ExpressionBody.Expression, indexer.ThisKeyword, propertySymbol == null ? null : propertySymbol.GetMethod, context, max);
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

                        IMethodSymbol? symbol = context.SemanticModel.GetDeclaredSymbol(accessor, context.CancellationToken) as IMethodSymbol;
                        AnalyzeSingle(body, accessor.Keyword, symbol, context, max);
                    }
                }

                return;
            }

            if (context.Node is EventDeclarationSyntax ev)
            {
                if (ev.AccessorList != null)
                {
                    foreach (AccessorDeclarationSyntax accessor in ev.AccessorList.Accessors)
                    {
                        SyntaxNode? body = AccessorBody(accessor);
                        if (body == null)
                        {
                            continue;
                        }

                        IMethodSymbol? symbol = context.SemanticModel.GetDeclaredSymbol(accessor, context.CancellationToken) as IMethodSymbol;
                        AnalyzeSingle(body, accessor.Keyword, symbol, context, max);
                    }
                }

                return;
            }

            if (context.Node is CompilationUnitSyntax compilationUnit)
            {
                System.Collections.Generic.List<GlobalStatementSyntax> globalStatements = new System.Collections.Generic.List<GlobalStatementSyntax>();
                foreach (MemberDeclarationSyntax member in compilationUnit.Members)
                {
                    if (member is GlobalStatementSyntax globalStatement)
                    {
                        globalStatements.Add(globalStatement);
                    }
                }

                if (globalStatements.Count > 0)
                {
                    Microsoft.CodeAnalysis.CSharp.Syntax.BlockSyntax block = SyntaxFactory.Block(globalStatements.Select(statement => statement.Statement));
                    SyntaxToken identifier = globalStatements[0].GetFirstToken();
                    AnalyzeSingle(block, identifier, null, context, max);
                    return;
                }
            }

            SyntaxNode? nodeBody = GetBody(context.Node);
            if (nodeBody == null)
            {
                return;
            }

            SyntaxToken id = GetIdentifier(context.Node);
            if (id == default)
            {
                return;
            }

            IMethodSymbol? methodSymbol = GetSymbol(context.Node, context);
            AnalyzeSingle(nodeBody, id, methodSymbol, context, max);
        }

        private static void AnalyzeSingle(SyntaxNode body, SyntaxToken identifier, IMethodSymbol? symbol, SyntaxNodeAnalysisContext context, int max)
        {
            int score = Score(body, symbol, context.SemanticModel);
            if (score <= max)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, identifier.GetLocation(), identifier.ValueText, score, max));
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

        private static SyntaxToken GetIdentifier(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    return method.Identifier;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.Identifier;
                case DestructorDeclarationSyntax destructor:
                    return destructor.Identifier;
                case OperatorDeclarationSyntax op:
                    return op.OperatorKeyword;
                case ConversionOperatorDeclarationSyntax conversion:
                    return conversion.OperatorKeyword;
                case AccessorDeclarationSyntax accessor:
                    return accessor.Keyword;
                default:
                    return default;
            }
        }

        private static IMethodSymbol? GetSymbol(SyntaxNode node, SyntaxNodeAnalysisContext context)
        {
            switch (node)
            {
                case PropertyDeclarationSyntax property:
                    IPropertySymbol? propertySymbol = context.SemanticModel.GetDeclaredSymbol(property, context.CancellationToken) as IPropertySymbol;
                    return propertySymbol == null ? null : propertySymbol.GetMethod;
                case IndexerDeclarationSyntax indexer:
                    IPropertySymbol? indexerSymbol = context.SemanticModel.GetDeclaredSymbol(indexer, context.CancellationToken) as IPropertySymbol;
                    return indexerSymbol == null ? null : indexerSymbol.GetMethod;
                default:
                    return context.SemanticModel.GetDeclaredSymbol(node, context.CancellationToken) as IMethodSymbol;
            }
        }

        private static IMethodSymbol? GetPropertyMethod(PropertyDeclarationSyntax property, SyntaxNodeAnalysisContext context)
        {
            IPropertySymbol? symbol = context.SemanticModel.GetDeclaredSymbol(property, context.CancellationToken) as IPropertySymbol;
            return symbol == null ? null : symbol.GetMethod;
        }

        internal static int Score(SyntaxNode body, IMethodSymbol? containingSymbol, SemanticModel model)
        {
            if (body == null)
            {
                return 0;
            }

            ComplexityWalker walker = new ComplexityWalker(containingSymbol, model);
            return walker.Visit(body, 0);
        }

        private sealed class ComplexityWalker
        {
            private readonly IMethodSymbol? containing;
            private readonly SemanticModel model;

            public ComplexityWalker(IMethodSymbol? containing, SemanticModel model)
            {
                this.containing = containing;
                this.model = model;
            }

            public int Visit(SyntaxNode node, int nesting)
            {
                if (node == null)
                {
                    return 0;
                }

                switch (node)
                {
                    case IfStatementSyntax ifStatement:
                        {
                            bool isElseIf = ifStatement.Parent is ElseClauseSyntax;
                            int total = 1;
                            if (!isElseIf)
                            {
                                total += nesting;
                            }

                            if (ifStatement.Condition != null)
                            {
                                total += VisitExpression(ifStatement.Condition, nesting);
                            }

                            if (ifStatement.Statement != null)
                            {
                                total += Visit(ifStatement.Statement, nesting + 1);
                            }

                            if (ifStatement.Else != null)
                            {
                                if (ifStatement.Else.Statement is IfStatementSyntax)
                                {
                                    total += Visit(ifStatement.Else.Statement, nesting);
                                }
                                else
                                {
                                    total += 1;
                                    if (ifStatement.Else.Statement != null)
                                    {
                                        total += Visit(ifStatement.Else.Statement, nesting + 1);
                                    }
                                }
                            }

                            return total;
                        }
                    case ConditionalExpressionSyntax conditional:
                        {
                            int total = 1 + nesting;
                            if (conditional.Condition != null)
                            {
                                total += VisitExpression(conditional.Condition, nesting);
                            }

                            if (conditional.WhenTrue != null)
                            {
                                total += Visit(conditional.WhenTrue, nesting + 1);
                            }

                            if (conditional.WhenFalse != null)
                            {
                                total += Visit(conditional.WhenFalse, nesting + 1);
                            }

                            return total;
                        }
                    case SwitchStatementSyntax switchStatement:
                        {
                            int total = 1 + nesting;
                            if (switchStatement.Expression != null)
                            {
                                total += VisitExpression(switchStatement.Expression, nesting);
                            }

                            foreach (SwitchSectionSyntax section in switchStatement.Sections)
                            {
                                foreach (StatementSyntax statement in section.Statements)
                                {
                                    total += Visit(statement, nesting + 1);
                                }
                            }

                            return total;
                        }
                    case SwitchExpressionSyntax switchExpression:
                        {
                            int total = 1 + nesting;
                            if (switchExpression.GoverningExpression != null)
                            {
                                total += VisitExpression(switchExpression.GoverningExpression, nesting);
                            }

                            foreach (SwitchExpressionArmSyntax arm in switchExpression.Arms)
                            {
                                if (arm.WhenClause != null)
                                {
                                    total += VisitExpression(arm.WhenClause.Condition, nesting);
                                }

                                if (arm.Expression != null)
                                {
                                    total += Visit(arm.Expression, nesting + 1);
                                }
                            }

                            return total;
                        }
                    case ForStatementSyntax forStatement:
                        {
                            int total = 1 + nesting;
                            if (forStatement.Declaration != null)
                            {
                                total += Visit(forStatement.Declaration, nesting);
                            }

                            if (forStatement.Condition != null)
                            {
                                total += VisitExpression(forStatement.Condition, nesting);
                            }

                            foreach (ExpressionSyntax increment in forStatement.Incrementors)
                            {
                                total += VisitExpression(increment, nesting);
                            }

                            if (forStatement.Statement != null)
                            {
                                total += Visit(forStatement.Statement, nesting + 1);
                            }

                            return total;
                        }
                    case ForEachStatementSyntax forEachStatement:
                        {
                            int total = 1 + nesting;
                            if (forEachStatement.Expression != null)
                            {
                                total += VisitExpression(forEachStatement.Expression, nesting);
                            }

                            if (forEachStatement.Statement != null)
                            {
                                total += Visit(forEachStatement.Statement, nesting + 1);
                            }

                            return total;
                        }
                    case WhileStatementSyntax whileStatement:
                        {
                            int total = 1 + nesting;
                            if (whileStatement.Condition != null)
                            {
                                total += VisitExpression(whileStatement.Condition, nesting);
                            }

                            if (whileStatement.Statement != null)
                            {
                                total += Visit(whileStatement.Statement, nesting + 1);
                            }

                            return total;
                        }
                    case DoStatementSyntax doStatement:
                        {
                            int total = 1 + nesting;
                            if (doStatement.Statement != null)
                            {
                                total += Visit(doStatement.Statement, nesting + 1);
                            }

                            if (doStatement.Condition != null)
                            {
                                total += VisitExpression(doStatement.Condition, nesting);
                            }

                            return total;
                        }
                    case TryStatementSyntax tryStatement:
                        {
                            int total = 0;
                            if (tryStatement.Block != null)
                            {
                                total += Visit(tryStatement.Block, nesting);
                            }

                            foreach (CatchClauseSyntax catchClause in tryStatement.Catches)
                            {
                                total += Visit(catchClause, nesting);
                            }

                            if (tryStatement.Finally != null && tryStatement.Finally.Block != null)
                            {
                                total += Visit(tryStatement.Finally.Block, nesting);
                            }

                            return total;
                        }
                    case CatchClauseSyntax catchClause:
                        {
                            int total = 1 + nesting;
                            if (catchClause.Filter != null && catchClause.Filter.FilterExpression != null)
                            {
                                total += VisitExpression(catchClause.Filter.FilterExpression, nesting);
                            }

                            if (catchClause.Block != null)
                            {
                                total += Visit(catchClause.Block, nesting + 1);
                            }

                            return total;
                        }
                    case GotoStatementSyntax:
                        {
                            return 1;
                        }
                    case SimpleLambdaExpressionSyntax simpleLambda:
                        {
                            if (simpleLambda.Body != null)
                            {
                                return Visit(simpleLambda.Body, nesting + 1);
                            }

                            return 0;
                        }
                    case ParenthesizedLambdaExpressionSyntax parenLambda:
                        {
                            if (parenLambda.Body != null)
                            {
                                return Visit(parenLambda.Body, nesting + 1);
                            }

                            return 0;
                        }
                    case AnonymousMethodExpressionSyntax anon:
                        {
                            if (anon.Block != null)
                            {
                                return Visit(anon.Block, nesting + 1);
                            }

                            return 0;
                        }
                    case LocalFunctionStatementSyntax localFunction:
                        {
                            if (localFunction.Body != null)
                            {
                                return Visit(localFunction.Body, nesting + 1);
                            }

                            if (localFunction.ExpressionBody != null && localFunction.ExpressionBody.Expression != null)
                            {
                                return Visit(localFunction.ExpressionBody.Expression, nesting + 1);
                            }

                            return 0;
                        }
                    case InvocationExpressionSyntax invocation:
                        {
                            int total = 0;
                            if (containing != null)
                            {
                                ISymbol? symbol = model.GetSymbolInfo(invocation, default(CancellationToken)).Symbol;
                                if (symbol is IMethodSymbol methodSymbol && SymbolEqualityComparer.Default.Equals(methodSymbol, containing))
                                {
                                    total += 1;
                                }
                            }

                            if (invocation.Expression != null)
                            {
                                total += Visit(invocation.Expression, nesting);
                            }

                            foreach (ExpressionSyntax expression in invocation.ArgumentList.Arguments.Select(argument => argument.Expression).Where(expression => expression != null))
                            {
                                total += VisitExpression(expression, nesting);
                            }

                            return total;
                        }
                    case BinaryPatternSyntax binaryPattern when binaryPattern.OperatorToken.IsKind(SyntaxKind.OrKeyword):
                        {
                            bool top = !(node.Parent is BinaryPatternSyntax parentPattern && parentPattern.OperatorToken.IsKind(SyntaxKind.OrKeyword));
                            int total = top ? 1 : 0;
                            if (binaryPattern.Left != null)
                            {
                                total += Visit(binaryPattern.Left, nesting);
                            }

                            if (binaryPattern.Right != null)
                            {
                                total += Visit(binaryPattern.Right, nesting);
                            }

                            return total;
                        }
                    case BinaryPatternSyntax binaryPattern when binaryPattern.OperatorToken.IsKind(SyntaxKind.AndKeyword):
                        {
                            bool top = !(node.Parent is BinaryPatternSyntax parentPattern && parentPattern.OperatorToken.IsKind(SyntaxKind.AndKeyword));
                            int total = top ? 1 : 0;
                            if (binaryPattern.Left != null)
                            {
                                total += Visit(binaryPattern.Left, nesting);
                            }

                            if (binaryPattern.Right != null)
                            {
                                total += Visit(binaryPattern.Right, nesting);
                            }

                            return total;
                        }
                    default:
                        {
                            int total = 0;
                            foreach (SyntaxNode child in node.ChildNodes())
                            {
                                total += Visit(child, nesting);
                            }

                            return total;
                        }
                }
            }

            private int VisitExpression(ExpressionSyntax expression, int nesting)
            {
                if (expression == null)
                {
                    return 0;
                }

                switch (expression)
                {
                    case ConditionalExpressionSyntax conditional:
                        return Visit(conditional, nesting);
                    case BinaryExpressionSyntax orExpression when orExpression.Kind() == SyntaxKind.LogicalOrExpression:
                        {
                            bool top = !(expression.Parent is BinaryExpressionSyntax parentExpression && parentExpression.Kind() == SyntaxKind.LogicalOrExpression);
                            int total = top ? 1 : 0;
                            if (orExpression.Left != null)
                            {
                                total += VisitExpression(orExpression.Left, nesting);
                            }

                            if (orExpression.Right != null)
                            {
                                total += VisitExpression(orExpression.Right, nesting);
                            }

                            return total;
                        }
                    case BinaryExpressionSyntax andExpression when andExpression.Kind() == SyntaxKind.LogicalAndExpression:
                        {
                            bool top = !(expression.Parent is BinaryExpressionSyntax parentExpression && parentExpression.Kind() == SyntaxKind.LogicalAndExpression);
                            int total = top ? 1 : 0;
                            if (andExpression.Left != null)
                            {
                                total += VisitExpression(andExpression.Left, nesting);
                            }

                            if (andExpression.Right != null)
                            {
                                total += VisitExpression(andExpression.Right, nesting);
                            }

                            return total;
                        }
                    case InvocationExpressionSyntax invocation:
                        return Visit(invocation, nesting);
                    case LambdaExpressionSyntax lambda:
                        return Visit(lambda, nesting);
                    case SwitchExpressionSyntax switchExpression:
                        return Visit(switchExpression, nesting);
                    default:
                        {
                            int total = 0;
                            foreach (SyntaxNode child in expression.ChildNodes())
                            {
                                if (child is ExpressionSyntax childExpression)
                                {
                                    total += VisitExpression(childExpression, nesting);
                                }
                                else if (child is PatternSyntax childPattern)
                                {
                                    total += Visit(childPattern, nesting);
                                }
                                else
                                {
                                    total += Visit(child, nesting);
                                }
                            }

                            return total;
                        }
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

    }
}
