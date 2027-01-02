// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Collections;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0020: CognitiveComplexityAnalyzer.
    /// Reports cognitive complexity too high for a method, constructor, destructor, operator, conversion operator, property/indexer/event accessor, or top-level statements.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CognitiveComplexityAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The maximum allowed cognitive complexity. Default 15.
        /// </summary>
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
            description: "A method, constructor, destructor, operator, conversion operator, property/indexer/event accessor, or top-level statement block has a cognitive complexity score greater than the configured maximum (aa0020.max_complexity, 15 by default). Split the member into smaller members to reduce complexity."
        );

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(Visit(nodeContext, reader), 
                    SyntaxKind.MethodDeclaration,
                    SyntaxKind.ConstructorDeclaration,
                    SyntaxKind.DestructorDeclaration,
                    SyntaxKind.OperatorDeclaration,
                    SyntaxKind.ConversionOperatorDeclaration,
                    SyntaxKind.PropertyDeclaration,
                    SyntaxKind.IndexerDeclaration,
                    SyntaxKind.EventDeclaration,
                    SyntaxKind.AccessorDeclaration);
            });
        }

        private static void Visit(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            // Capture member identifier and containing symbol for diagnostics
            string? memberName = null;
            Location? memberLocation = null;
            IMethodSymbol? containingMethod = null;
            INamedTypeSymbol? containingType = null;

            // Get method/constructor name and location
            switch (context.Node)
            {
                case MethodDeclarationSyntax method:
                    memberName = method.Identifier.Text;
                    memberLocation = method.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = method.Parent as INamedTypeSymbol;
                    break;
                case ConstructorDeclarationSyntax ctor:
                    memberName = ctor.Identifier.Text;
                    memberLocation = ctor.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = ctor.Parent as INamedTypeSymbol;
                    break;
                case DestructorDeclarationSyntax destructor:
                    memberName = destructor.Identifier.Text;
                    memberLocation = destructor.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = destructor.Parent as INamedTypeSymbol;
                    break;
                case OperatorDeclarationSyntax op:
                    memberName = op.Identifier.Text;
                    memberLocation = op.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = op.Parent as INamedTypeSymbol;
                    break;
                case ConversionOperatorDeclarationSyntax conversion:
                    memberName = conversion.Identifier.Text;
                    memberLocation = conversion.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = conversion.Parent as INamedTypeSymbol;
                    break;
                case PropertyDeclarationSyntax prop:
                    memberName = prop.Identifier.Text;
                    memberLocation = prop.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = prop.Parent as INamedTypeSymbol;
                    break;
                case IndexerDeclarationSyntax indexer:
                    memberName = indexer.Identifier.Text;
                    memberLocation = indexer.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = indexer.Parent as INamedTypeSymbol;
                    break;
                case EventDeclarationSyntax ev:
                    memberName = ev.Identifier.Text;
                    memberLocation = ev.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = ev.Parent as INamedTypeSymbol;
                    break;
                case AccessorDeclarationSyntax accessor:
                    // For accessors, the diagnostic is reported on the accessor keyword.
                    memberName = accessor.Identifier.Text;
                    memberLocation = accessor.Identifier.GetLocation();
                    containingMethod = (IMethodSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
                    containingType = accessor.Parent as INamedTypeSymbol;
                    break;
                default:
                    return;
            }

            // Compute score for the member body
            int score = ComputeScore(context, reader, containingMethod, containingType);
            if (score > GetMaxComplexity(reader))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, memberLocation, memberName, score, GetMaxComplexity(reader)));
            }
        }

        private static int GetMaxComplexity(AnalyzerOptionsReader reader)
        {
            return reader.GetInt(context: null, key: MaxComplexityKey, defaultValue: DefaultMaxComplexity, min: 1, max: 255);
        }

        private static int ComputeScore(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, IMethodSymbol? containingMethod, INamedTypeSymbol? containingType)
        {
            // We need to traverse the member's body (or top-level statements) and compute the score.
            // For simplicity, we will process the entire syntax tree of the member's body or the top-level statements.
            // The body is accessible via the containing declaration's syntax node.
            // We'll use a walker that tracks nesting level and score.

            var walker = new CognitiveComplexityWalker(context, reader, containingMethod, containingType);
            walker.ComputeScore();
            return walker.Score;
        }

        private class CognitiveComplexityWalker
        {
            private readonly SyntaxNodeAnalysisContext _context;
            private readonly AnalyzerOptionsReader _reader;
            private readonly IMethodSymbol? _containingMethod;
            private readonly INamedTypeSymbol? _containingType;

            public int Score { get; private set; }
            private int _nestingLevel;
            private readonly Stack<int> _nestingStack = new();
            private string? _currentMemberName;
            private Location? _currentMemberLocation;

            public CognitiveComplexityWalker(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, IMethodSymbol? containingMethod, INamedTypeSymbol? containingType)
            {
                _context = context;
                _reader = reader;
                _containingMethod = containingMethod;
                _containingType = containingType;
            }

            public void ComputeScore()
            {
                // Walk the root node (the member declaration) and process its children.
                // For methods, we need to process the body statements.
                // The body is the first child after the identifier and modifiers.
                var root = _context.Node;
                // For method declarations, the body is the first statement after the semicolon (if any) or the block.
                // We'll just traverse all nodes under the member declaration.
                var walker = new CSharpSyntaxWalker(_context, ComputeScoreAction);
                walker.Walk(root);
            }

            private void ComputeScoreAction(SyntaxNodeAnalysisContext nodeContext)
            {
                // Capture member name/location for diagnostics
                if (nodeContext.Node is MethodDeclarationSyntax method)
                {
                    _currentMemberName = method.Identifier.Text;
                    _currentMemberLocation = method.Identifier.GetLocation();
                }
                else if (nodeContext.Node is ConstructorDeclarationSyntax ctor)
                {
                    _currentMemberName = ctor.Identifier.Text;
                    _currentMemberLocation = ctor.Identifier.GetLocation();
                }
                else if (nodeContext.Node is DestructorDeclarationSyntax destructor)
                {
                    _currentMemberName = destructor.Identifier.Text;
                    _currentMemberLocation = destructor.Identifier.GetLocation();
                }
                else if (nodeContext.Node is OperatorDeclarationSyntax op)
                {
                    _currentMemberName = op.Identifier.Text;
                    _currentMemberLocation = op.Identifier.GetLocation();
                }
                else if (nodeContext.Node is ConversionOperatorDeclarationSyntax conversion)
                {
                    _currentMemberName = conversion.Identifier.Text;
                    _currentMemberLocation = conversion.Identifier.GetLocation();
                }
                else if (nodeContext.Node is PropertyDeclarationSyntax prop)
                {
                    _currentMemberName = prop.Identifier.Text;
                    _currentMemberLocation = prop.Identifier.GetLocation();
                }
                else if (nodeContext.Node is IndexerDeclarationSyntax indexer)
                {
                    _currentMemberName = indexer.Identifier.Text;
                    _currentMemberLocation = indexer.Identifier.GetLocation();
                }
                else if (nodeContext.Node is EventDeclarationSyntax ev)
                {
                    _currentMemberName = ev.Identifier.Text;
                    _currentMemberLocation = ev.Identifier.GetLocation();
                }
                else if (nodeContext.Node is AccessorDeclarationSyntax accessor)
                {
                    _currentMemberName = accessor.Identifier.Text;
                    _currentMemberLocation = accessor.Identifier.GetLocation();
                }

                // Process the node
                switch (nodeContext.Node)
                {
                    case IfStatementSyntax ifStmt:
                        HandleIfStatement(nodeContext, ifStmt);
                        break;
                    case ConditionalExpressionSyntax conditionalExpr:
                        HandleConditionalExpression(nodeContext, conditionalExpr);
                        break;
                    case SwitchStatementSyntax switchStmt:
                        HandleSwitchStatement(nodeContext, switchStmt);
                        break;
                    case SwitchExpressionSyntax switchExpr:
                        HandleSwitchExpression(nodeContext, switchExpr);
                        break;
                    case ForStatementSyntax forStmt:
                        HandleForStatement(nodeContext, forStmt);
                        break;
                    case ForeachStatementSyntax foreachStmt:
                        HandleForeachStatement(nodeContext, foreachStmt);
                        break;
                    case WhileStatementSyntax whileStmt:
                        HandleWhileStatement(nodeContext, whileStmt);
                        break;
                    case DoStatementSyntax doStmt:
                        HandleDoStatement(nodeContext, doStmt);
                        break;
                    case CatchClauseSyntax catchClause:
                        HandleCatchClause(nodeContext, catchClause);
                        break;
                    case GotoStatementSyntax gotoStmt:
                        HandleGotoStatement(nodeContext, gotoStmt);
                        break;
                    case BinaryExpressionSyntax binaryExpr:
                        HandleBinaryExpression(nodeContext, binaryExpr);
                        break;
                    case InvocationExpressionSyntax invocationExpr:
                        HandleInvocationExpression(nodeContext, invocationExpr);
                        break;
                    // Add more node kinds as needed
                }
            }

            private void HandleIfStatement(SyntaxNodeAnalysisContext nodeContext, IfStatementSyntax ifStmt)
            {
                // Check if this is an else-if
                bool isElseIf = false;
                // An else-if is represented by an IfStatementSyntax that is the else clause of another IfStatementSyntax.
                // In Roslyn, the else clause is an IfStatementSyntax inside an ElseClauseSyntax.
                // Simplify: if the parent of ifStmt is an ElseClauseSyntax, then it's an else-if.
                if (ifStmt.Parent is ElseClauseSyntax)
                {
                    isElseIf = true;
                }

                // Add +1 for the if/else-if keyword
                int add = 1;
                if (!isElseIf)
                {
                    // Regular if: add nesting level
                    add += _nestingLevel;
                }

                Score += add;

                // Nesting: increase depth for the body of the if (including else-if bodies)
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;

                // Visit the body (if any)
                foreach (var stmt in ifStmt.Statement?.Statements ?? Enumerable.Empty<StatementSyntax>())
                {
                    // The body may be a block or a single statement.
                    // For a block, we need to visit each statement.
                    if (ifStmt.Statement is BlockSyntax block)
                    {
                        foreach (var subStmt in block.Statements)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, subStmt));
                        }
                    }
                    else if (ifStmt.Statement != null)
                    {
                        // Single statement
                        nodeContext.QueueMessage(new Message(nodeContext, ifStmt.Statement));
                    }
                }

                // Decrease nesting level after processing the body
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleConditionalExpression(SyntaxNodeAnalysisContext nodeContext, ConditionalExpressionSyntax condExpr)
            {
                // ?: adds +1 and nesting level
                Score += 1 + _nestingLevel;
                // Visit true and false branches
                if (condExpr.TrueBranch != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, condExpr.TrueBranch));
                }
                if (condExpr.FalseBranch != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, condExpr.FalseBranch));
                }
            }

            private void HandleSwitchStatement(SyntaxNodeAnalysisContext nodeContext, SwitchStatementSyntax switchStmt)
            {
                Score += 1 + _nestingLevel;
                foreach (var section in switchStmt.Sections)
                {
                    // Each section header adds nesting level for its statements
                    foreach (var stmt in section.Statements)
                    {
                        nodeContext.QueueMessage(new Message(nodeContext, stmt));
                    }
                }
            }

            private void HandleSwitchExpression(SyntaxNodeAnalysisContext nodeContext, SwitchExpressionSyntax switchExpr)
            {
                Score += 1 + _nestingLevel;
                foreach (var arm in switchExpr.Arms)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, arm));
                }
            }

            private void HandleForStatement(SyntaxNodeAnalysisContext nodeContext, ForStatementSyntax forStmt)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                // Visit the loop body
                if (forStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, forStmt.Statement));
                }
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleForeachStatement(SyntaxNodeAnalysisContext nodeContext, ForeachStatementSyntax foreachStmt)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                if (foreachStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, foreachStmt.Statement));
                }
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleWhileStatement(SyntaxNodeAnalysisContext nodeContext, WhileStatementSyntax whileStmt)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                if (whileStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, whileStmt.Statement));
                }
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleDoStatement(SyntaxNodeAnalysisContext nodeContext, DoStatementSyntax doStmt)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                if (doStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, doStmt.Statement));
                }
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleCatchClause(SyntaxNodeAnalysisContext nodeContext, CatchClauseSyntax catchClause)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                if (catchClause.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, catchClause.Statement));
                }
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleGotoStatement(SyntaxNodeAnalysisContext nodeContext, GotoStatementSyntax gotoStmt)
            {
                Score += 1 + _nestingLevel;
                _nestingStack.Push(_nestingLevel);
                _nestingLevel++;
                // The target of goto is not a nested block, so no further nesting change.
                _nestingLevel = _nestingStack.Pop();
            }

            private void HandleBinaryExpression(SyntaxNodeAnalysisContext nodeContext, BinaryExpressionSyntax binaryExpr)
            {
                // Count each && or || operator as +1
                if (binaryExpr.OperatorKind == SyntaxKind.LogicalAndExpression || binaryExpr.OperatorKind == SyntaxKind.LogicalOrExpression)
                {
                    Score += 1; // per operator
                }
            }

            private void HandleInvocationExpression(SyntaxNodeAnalysisContext nodeContext, InvocationExpressionSyntax invocationExpr)
            {
                // Check for recursive call: method invocation whose symbol equals the containing method symbol
                var methodSymbol = context.SemanticModel.GetSymbolFromSyntax(invocationExpr);
                if (methodSymbol != null && _containingMethod != null &&
                    SymbolEqualityComparer.Default.Equals(methodSymbol, _containingMethod))
                {
                    Score += 1;
                }
            }

            // Helper to queue messages for later reporting (not used in this simplified version)
            private void QueueMessage(Message message) { }
        }
    }
}