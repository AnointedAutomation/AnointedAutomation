// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Collections;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0021: NestingDepthAnalyzer.
    /// Reports control flow nesting depth too high for a method, constructor, destructor, operator, conversion operator, property/indexer/event accessor, or top-level statements.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NestingDepthAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The maximum allowed nesting depth. Default 3.
        /// </summary>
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
            description: "Control flow nesting depth (if, switch, for, foreach, while, do, try) exceeds the configured maximum (aa0021.max_depth, 3 by default). Extract a method or invert a condition to reduce depth."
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
                    SyntaxKind.AccessorDeclaration,
                    SyntaxKind.Block);
            });
        }

        private static void Visit(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            // Capture member identifier for diagnostics
            string? memberName = null;
            Location? memberLocation = null;

            switch (context.Node)
            {
                case MethodDeclarationSyntax method:
                    memberName = method.Identifier.Text;
                    memberLocation = method.Identifier.GetLocation();
                    break;
                case ConstructorDeclarationSyntax ctor:
                    memberName = ctor.Identifier.Text;
                    memberLocation = ctor.Identifier.GetLocation();
                    break;
                case DestructorDeclarationSyntax destructor:
                    memberName = destructor.Identifier.Text;
                    memberLocation = destructor.Identifier.GetLocation();
                    break;
                case OperatorDeclarationSyntax op:
                    memberName = op.Identifier.Text;
                    memberLocation = op.Identifier.GetLocation();
                    break;
                case ConversionOperatorDeclarationSyntax conversion:
                    memberName = conversion.Identifier.Text;
                    memberLocation = conversion.Identifier.GetLocation();
                    break;
                case PropertyDeclarationSyntax prop:
                    memberName = prop.Identifier.Text;
                    memberLocation = prop.Identifier.GetLocation();
                    break;
                case IndexerDeclarationSyntax indexer:
                    memberName = indexer.Identifier.Text;
                    memberLocation = indexer.Identifier.GetLocation();
                    break;
                case EventDeclarationSyntax ev:
                    memberName = ev.Identifier.Text;
                    memberLocation = ev.Identifier.GetLocation();
                    break;
                case AccessorDeclarationSyntax accessor:
                    memberName = accessor.Identifier.Text;
                    memberLocation = accessor.Identifier.GetLocation();
                    break;
                case BlockSyntax block:
                    // Top-level statements or statements within a block
                    // We'll handle depth tracking in the block visitor
                    break;
                default:
                    return;
            }

            // Use a depth tracker
            var depthTracker = new NestingDepthTracker(context, reader, memberName, memberLocation);
            depthTracker.Track(context);
        }

        private class NestingDepthTracker
        {
            private readonly SyntaxNodeAnalysisContext _context;
            private readonly AnalyzerOptionsReader _reader;
            private readonly string? _memberName;
            private readonly Location? _memberLocation;
            private int _depth;
            private readonly Stack<int> _depthStack = new();

            public NestingDepthTracker(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, string? memberName, Location? memberLocation)
            {
                _context = context;
                _reader = reader;
                _memberName = memberName;
                _memberLocation = memberLocation;
                _depth = 0;
            }

            public void Track(SyntaxNodeAnalysisContext nodeContext)
            {
                // Process the node
                switch (nodeContext.Node)
                {
                    case IfStatementSyntax ifStmt:
                        TrackIfStatement(nodeContext, ifStmt);
                        break;
                    case SwitchStatementSyntax switchStmt:
                        TrackSwitchStatement(nodeContext, switchStmt);
                        break;
                    case ForStatementSyntax forStmt:
                        TrackForStatement(nodeContext, forStmt);
                        break;
                    case ForeachStatementSyntax foreachStmt:
                        TrackForeachStatement(nodeContext, foreachStmt);
                        break;
                    case WhileStatementSyntax whileStmt:
                        TrackWhileStatement(nodeContext, whileStmt);
                        break;
                    case DoStatementSyntax doStmt:
                        TrackDoStatement(nodeContext, doStmt);
                        break;
                    case TryStatementSyntax tryStmt:
                        TrackTryStatement(nodeContext, tryStmt);
                        break;
                    case BlockSyntax block:
                        // Enter block: depth unchanged, but we need to visit its statements
                        foreach (var stmt in block.Statements)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, stmt));
                        }
                        break;
                    case LambdaExpressionSyntax lambda:
                        // Lambda resets depth to 0
                        _depth = 0;
                        if (lambda.Body != null)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, lambda.Body));
                        }
                        break;
                    case LocalFunctionStatementSyntax localFunc:
                        // Local function resets depth to 0
                        _depth = 0;
                        if (localFunc.Body != null)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, localFunc.Body));
                        }
                        break;
                }
            }

            private void TrackIfStatement(SyntaxNodeAnalysisContext nodeContext, IfStatementSyntax ifStmt)
            {
                // Determine current depth before entering the if body
                int depthBefore = _depth;

                // If this is an else-if, depth remains the same as the if it follows
                bool isElseIf = false;
                if (ifStmt.Parent is ElseClauseSyntax)
                {
                    isElseIf = true;
                }

                // Depth does not change for else-if; it continues the depth of the preceding if
                if (!isElseIf)
                {
                    // Regular if: increase depth by 1 for the body
                    _depth = depthBefore + 1;
                }

                // Check if depth exceeds max
                int maxDepth = GetMaxDepth(_reader);
                if (_depth > maxDepth)
                {
                    // Report diagnostic at the if keyword
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, maxDepth));
                }

                // Process the body with the updated depth
                foreach (var stmt in ifStmt.Statement?.Statements ?? Enumerable.Empty<StatementSyntax>())
                {
                    nodeContext.QueueMessage(new Message(nodeContext, stmt));
                }

                // Restore depth after body
                _depth = depthBefore;
            }

            private void TrackSwitchStatement(SyntaxNodeAnalysisContext nodeContext, SwitchStatementSyntax switchStmt)
            {
                // Switch statement increases depth by 1 for its sections
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                foreach (var section in switchStmt.Sections)
                {
                    foreach (var stmt in section.Statements)
                    {
                        nodeContext.QueueMessage(new Message(nodeContext, stmt));
                    }
                }
            }

            private void TrackForStatement(SyntaxNodeAnalysisContext nodeContext, ForStatementSyntax forStmt)
            {
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                // Visit the loop body
                if (forStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, forStmt.Statement));
                }
            }

            private void TrackForeachStatement(SyntaxNodeAnalysisContext nodeContext, ForeachStatementSyntax foreachStmt)
            {
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                if (foreachStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, foreachStmt.Statement));
                }
            }

            private void TrackWhileStatement(SyntaxNodeAnalysisContext nodeContext, WhileStatementSyntax whileStmt)
            {
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                if (whileStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, whileStmt.Statement));
                }
            }

            private void TrackDoStatement(SyntaxNodeAnalysisContext nodeContext, DoStatementSyntax doStmt)
            {
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                if (doStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, doStmt.Statement));
                }
            }

            private void TrackTryStatement(SyntaxNodeAnalysisContext nodeContext, TryStatementSyntax tryStmt)
            {
                // try increases depth by 1
                _depth = _depth + 1;
                if (_depth > GetMaxDepth(_reader))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, _memberLocation, _memberName, _depth, GetMaxDepth(_reader)));
                }

                // Visit the try block
                if (tryStmt.Statement != null)
                {
                    nodeContext.QueueMessage(new Message(nodeContext, tryStmt.Statement));
                }

                // Visit the catch and finally blocks (if any) - they are nested within the try block
                foreach (var child in tryStmt.ChildNodes)
                {
                    if (child is CatchClauseSyntax catchClause)
                    {
                        // catch clause is part of the try block, depth already includes try
                        if (catchClause.Statement != null)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, catchClause.Statement));
                        }
                    }
                    else if (child is BlockSyntax block)
                    {
                        foreach (var stmt in block.Statements)
                        {
                            nodeContext.QueueMessage(new Message(nodeContext, stmt));
                        }
                    }
                }
            }

            private int GetMaxDepth(AnalyzerOptionsReader reader)
            {
                return reader.GetInt(context: null, key: MaxDepthKey, defaultValue: DefaultMaxDepth, min: 0, max: 100);
            }
        }
    }
}