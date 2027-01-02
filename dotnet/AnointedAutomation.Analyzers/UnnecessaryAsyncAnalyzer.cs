// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
#pragma warning disable
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0034: report unnecessary async/await (method can be made synchronous).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UnnecessaryAsyncAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0034.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule32,
            title: "Unnecessary async/await",
            messageFormat: "Consider making this method synchronous: {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The method can be made synchronous without changing behaviour.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the syntax node analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeMethodDeclaration, SyntaxKind.MethodDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeLocalFunctionDeclaration, SyntaxKind.LocalFunctionStatement);
        }

        private static void AnalyzeMethodDeclaration(SyntaxNodeAnalysisContext context)
        {
            MethodDeclarationSyntax node = (MethodDeclarationSyntax)context.Node;
            if (GeneratedCode.IsGenerated(node.SyntaxTree))
            {
                return;
            }

            if (!Helpers.IsAsync(node) || Helpers.HasEventArgsParameter(node, context.SemanticModel) || Helpers.HasObjectStateParameter(node) || Helpers.IsTestMethod(node))
            {
                return;
            }

            AnalyzeAsyncFunction(context, node, node.Identifier.Text, node.Body, node.ExpressionBody, node.ReturnType, Helpers.ReturnsVoid(node));
        }

        private static void AnalyzeLocalFunctionDeclaration(SyntaxNodeAnalysisContext context)
        {
            LocalFunctionStatementSyntax node = (LocalFunctionStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(node.SyntaxTree))
            {
                return;
            }

            if (!node.Modifiers.Any(m => m.IsKind(SyntaxKind.AsyncKeyword)))
            {
                return;
            }

            bool returnsVoid = node.ReturnType is PredefinedTypeSyntax predefined &&
                              predefined.Keyword.IsKind(SyntaxKind.VoidKeyword);

            AnalyzeAsyncFunction(context, node, node.Identifier.Text, node.Body, node.ExpressionBody, node.ReturnType, returnsVoid);
        }

        private static void AnalyzeAsyncFunction(
            SyntaxNodeAnalysisContext context,
            SyntaxNode functionNode,
            string functionName,
            BlockSyntax? body,
            ArrowExpressionClauseSyntax? expressionBody,
            TypeSyntax returnType,
            bool returnsVoid)
        {
            Diagnostic diagnostic = Diagnostic.Create(Rule, functionNode.GetLocation(), functionName);

            bool IsUnderNestedFunction(SyntaxNode node)
            {
                SyntaxNode? current = node.Parent;
                while (current != null && current != functionNode)
                {
                    if (current is LambdaExpressionSyntax || current is LocalFunctionStatementSyntax)
                    {
                        return true;
                    }
                    current = current.Parent;
                }
                return false;
            }

            List<ForEachStatementSyntax> awaitForEachStatements = functionNode.DescendantNodes()
                .OfType<ForEachStatementSyntax>()
                .Where(a => a.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword) && !IsUnderNestedFunction(a))
                .ToList();

            if (awaitForEachStatements.Any())
            {
                return;
            }

            List<AwaitExpressionSyntax> awaitExpressions = functionNode.DescendantNodes()
                .OfType<AwaitExpressionSyntax>()
                .Where(a => !IsUnderNestedFunction(a))
                .ToList();

            if (body == null && expressionBody != null && expressionBody.Expression.Kind() == SyntaxKind.AwaitExpression)
            {
                TypeInfo returnExpressionType = context.SemanticModel.GetTypeInfo(expressionBody.Expression, context.CancellationToken);
                if (Helpers.IsImplicitTypeCasting(returnExpressionType))
                {
                    return;
                }

                if (awaitExpressions.Count > 1)
                {
                    return;
                }

                if (!WillFixedExpressionBeCorrect(awaitExpressions[0], context, returnType, returnsVoid))
                {
                    return;
                }

                context.ReportDiagnostic(diagnostic);
                return;
            }

            if (body == null || context.SemanticModel == null)
            {
                return;
            }

            ControlFlowAnalysis? controlFlow = context.SemanticModel.AnalyzeControlFlow(body);
            ImmutableArray<SyntaxNode> returnStatements;
            if (controlFlow == null)
            {
                returnStatements = ImmutableArray<SyntaxNode>.Empty;
            }
            else
            {
                returnStatements = controlFlow.ReturnStatements;
            }
            int numAwaitsToRemove = 0;

            if (returnStatements.Any())
            {
                foreach (SyntaxNode temp in returnStatements)
                {
                    ReturnStatementSyntax? returnStatement = temp as ReturnStatementSyntax;
                    if (returnStatement?.Expression?.Kind() != SyntaxKind.AwaitExpression)
                    {
                        return;
                    }

                    if (IsInUsingOrTryScope(returnStatement, functionNode))
                    {
                        return;
                    }

                    TypeInfo returnExpressionType = context.SemanticModel.GetTypeInfo(returnStatement.Expression!, context.CancellationToken);
                    if (Helpers.IsImplicitTypeCasting(returnExpressionType))
                    {
                        return;
                    }

                    if (!WillFixedExpressionBeCorrect(returnStatement.Expression as AwaitExpressionSyntax, context, returnType, returnsVoid))
                    {
                        return;
                    }

                    numAwaitsToRemove++;
                }
            }
            else
            {
                StatementSyntax? lastStatement = body.Statements.LastOrDefault();
                if (lastStatement is BlockSyntax block)
                {
                    lastStatement = block.Statements.LastOrDefault();
                }

                if ((lastStatement as ExpressionStatementSyntax)?.Expression?.Kind() == SyntaxKind.AwaitExpression)
                {
                    if (IsInUsingOrTryScope(lastStatement!, functionNode))
                    {
                        return;
                    }

                    if (!WillFixedExpressionBeCorrect((lastStatement as ExpressionStatementSyntax)?.Expression as AwaitExpressionSyntax, context, returnType, returnsVoid))
                    {
                        return;
                    }

                    numAwaitsToRemove++;
                }
                else if (lastStatement is IfStatementSyntax)
                {
                    List<AwaitExpressionSyntax>? terminalIfElseAwaits = GetTerminalIfElseAwaits(body, functionNode, awaitExpressions, context, returnType, returnsVoid);
                    if (terminalIfElseAwaits == null)
                    {
                        return;
                    }

                    numAwaitsToRemove += terminalIfElseAwaits.Count;
                }
                else
                {
                    return;
                }
            }

            if (numAwaitsToRemove < awaitExpressions.Count)
            {
                return;
            }

            context.ReportDiagnostic(diagnostic);
        }

        private static bool IsInUsingOrTryScope(SyntaxNode node, SyntaxNode root)
        {
            if (node == root)
            {
                return false;
            }

            SyntaxNode? parent = node.Parent;
            if (parent == null)
            {
                return false;
            }

            SyntaxKind kind = parent.Kind();
            if (kind == SyntaxKind.TryStatement || kind == SyntaxKind.UsingStatement)
            {
                return true;
            }

            foreach (SyntaxNode sibling in parent.ChildNodes())
            {
                if (sibling == node)
                {
                    break;
                }

                if (sibling is LocalDeclarationStatementSyntax declaration)
                {
                    if (declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
                    {
                        return true;
                    }
                }
            }

            return IsInUsingOrTryScope(parent, root);
        }

        private static List<AwaitExpressionSyntax>? GetTerminalIfElseAwaits(
            BlockSyntax body,
            SyntaxNode functionNode,
            List<AwaitExpressionSyntax> allAwaitExpressions,
            SyntaxNodeAnalysisContext context,
            TypeSyntax returnType,
            bool returnsVoid)
        {
            StatementSyntax? lastStatement = body.Statements.LastOrDefault();
            if (lastStatement == null)
            {
                return null;
            }

            if (lastStatement is BlockSyntax block)
            {
                lastStatement = block.Statements.LastOrDefault();
                if (lastStatement == null)
                {
                    return null;
                }
            }

            if (!(lastStatement is IfStatementSyntax ifStatement))
            {
                return null;
            }

            List<AwaitExpressionSyntax> terminalAwaits = new List<AwaitExpressionSyntax>();
            if (!CollectTerminalAwaitsFromIfElse(ifStatement, terminalAwaits, functionNode, returnType, returnsVoid, allAwaitExpressions, context))
            {
                return null;
            }

            return terminalAwaits;
        }

        private static bool CollectTerminalAwaitsFromIfElse(
            IfStatementSyntax ifStatement,
            List<AwaitExpressionSyntax> terminalAwaits,
            SyntaxNode functionNode,
            TypeSyntax returnType,
            bool returnsVoid,
            List<AwaitExpressionSyntax> allAwaitExpressions,
            SyntaxNodeAnalysisContext context)
        {
            if (!CollectTerminalAwaitFromBranch(ifStatement.Statement, terminalAwaits, functionNode, returnType, returnsVoid, allAwaitExpressions, context))
            {
                return false;
            }

            if (ifStatement.Else == null)
            {
                return false;
            }

            StatementSyntax elseStatement = ifStatement.Else.Statement;
            if (elseStatement is IfStatementSyntax nestedIf)
            {
                return CollectTerminalAwaitsFromIfElse(nestedIf, terminalAwaits, functionNode, returnType, returnsVoid, allAwaitExpressions, context);
            }

            return CollectTerminalAwaitFromBranch(elseStatement, terminalAwaits, functionNode, returnType, returnsVoid, allAwaitExpressions, context);
        }

        private static bool CollectTerminalAwaitFromBranch(
            StatementSyntax branchStatement,
            List<AwaitExpressionSyntax> terminalAwaits,
            SyntaxNode functionNode,
            TypeSyntax returnType,
            bool returnsVoid,
            List<AwaitExpressionSyntax> allAwaitExpressions,
            SyntaxNodeAnalysisContext context)
        {
            StatementSyntax? lastStatement = branchStatement;
            if (branchStatement is BlockSyntax block)
            {
                lastStatement = block.Statements.LastOrDefault();
                if (lastStatement == null)
                {
                    return false;
                }
            }

            if (!(lastStatement is ExpressionStatementSyntax exprStmt))
            {
                return false;
            }

            if (!(exprStmt.Expression is AwaitExpressionSyntax awaitExpr))
            {
                return false;
            }

            if (!allAwaitExpressions.Contains(awaitExpr))
            {
                return false;
            }

            if (IsInUsingOrTryScope(lastStatement, functionNode))
            {
                return false;
            }

            ExpressionSyntax fixedExpression = Helpers.RemoveConfigureAwait(awaitExpr.Expression);
            TypeInfo fixedExpressionType = context.SemanticModel.GetTypeInfo(fixedExpression, context.CancellationToken);
            if (!TryFixedExpressionConversion(context, fixedExpressionType, returnType, returnsVoid))
            {
                return false;
            }

            List<AwaitExpressionSyntax> awaitsInBranch = branchStatement.DescendantNodes()
                .OfType<AwaitExpressionSyntax>()
                .Where(a => !IsUnderNestedFunction(a, functionNode))
                .ToList();

            if (awaitsInBranch.Count != 1)
            {
                return false;
            }

            terminalAwaits.Add(awaitExpr);
            return true;
        }

        private static bool IsUnderNestedFunction(SyntaxNode node, SyntaxNode functionNode)
        {
            SyntaxNode? current = node.Parent;
            while (current != null && current != functionNode)
            {
                if (current is LambdaExpressionSyntax || current is LocalFunctionStatementSyntax)
                {
                    return true;
                }
                current = current.Parent;
            }
            return false;
        }

        private static bool WillFixedExpressionBeCorrect(AwaitExpressionSyntax? fixableExpression, SyntaxNodeAnalysisContext context, TypeSyntax returnType, bool returnsVoid)
        {
            if (fixableExpression == null)
            {
                return false;
            }

            ExpressionSyntax fixedExpression = Helpers.RemoveConfigureAwait(fixableExpression.Expression);
            TypeInfo fixedExpressionType = context.SemanticModel.GetTypeInfo(fixedExpression, context.CancellationToken);
            return TryFixedExpressionConversion(context, fixedExpressionType, returnType, returnsVoid);
        }

        private static bool TryFixedExpressionConversion(SyntaxNodeAnalysisContext context, TypeInfo fixedExpressionType, TypeSyntax returnType, bool returnsVoid)
        {
            if (fixedExpressionType.Type == null)
            {
                return false;
            }

            ITypeSymbol? desiredReturnType;
            if (returnsVoid)
            {
                desiredReturnType = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
                if (desiredReturnType == null)
                {
                    return false;
                }
            }
            else
            {
                desiredReturnType = context.SemanticModel.GetTypeInfo(returnType, context.CancellationToken).Type;
                if (desiredReturnType == null)
                {
                    return false;
                }
            }

            ITypeSymbol? fixedType = fixedExpressionType.Type;
            ITypeSymbol? desiredType = desiredReturnType;
            if (fixedType == null || desiredType == null)
            {
                return false;
            }

            // A method returning Task<T?> cannot be made synchronous by removing await when the
            // awaited expression is Task<T>: returning it directly would be Task<T>, which does
            // not match Task<T?> (CS8619). Only treat the await as removable when the types agree
            // including nullability.
            if (!SymbolEqualityComparer.IncludeNullability.Equals(fixedType, desiredType))
            {
                return false;
            }

            Conversion conversion = context.SemanticModel.Compilation.ClassifyConversion(fixedType, desiredType);
            return conversion.Exists && conversion.IsImplicit;
        }

        private static class Helpers
        {
            public static bool IsAsync(MethodDeclarationSyntax method)
            {
                return method.Modifiers.ToString().Contains("async");
            }

            public static bool IsTestMethod(MethodDeclarationSyntax method)
            {
                return method.AttributeLists.Any(a => a.Attributes.ToString().Contains("TestMethod"));
            }

            public static bool HasEventArgsParameter(MethodDeclarationSyntax method, SemanticModel semanticModel)
            {
                if (method.ParameterList == null)
                {
                    return false;
                }

                foreach (TypeSyntax? parameterType in method.ParameterList.Parameters.Select(p => p.Type))
                {
                    if (parameterType == null)
                    {
                        continue;
                    }

                    TypeInfo typeInfo = semanticModel.GetTypeInfo(parameterType, CancellationToken.None);
                    ITypeSymbol? type = typeInfo.Type;
                    if (type == null)
                    {
                        continue;
                    }

                    ITypeSymbol? current = type;
                    while (current != null)
                    {
                        INamespaceSymbol? containingNamespace = current.ContainingNamespace;
                        if (containingNamespace != null && string.Equals(containingNamespace.ToDisplayString(), "System", StringComparison.Ordinal) && string.Equals(current.Name, "EventArgs", StringComparison.Ordinal))
                        {
                            return true;
                        }
                        current = current.BaseType;
                    }
                }

                return false;
            }

            public static bool HasObjectStateParameter(MethodDeclarationSyntax method)
            {
                if (method.ParameterList == null || method.ParameterList.Parameters.Count != 1)
                {
                    return false;
                }

                TypeSyntax? parameterType = method.ParameterList.Parameters[0].Type;
                if (parameterType == null)
                {
                    return false;
                }

                return string.Equals(parameterType.ToString(), "object", StringComparison.Ordinal);
            }

            public static bool ReturnsVoid(MethodDeclarationSyntax method)
            {
                return string.Equals(method.ReturnType.ToString(), "void", StringComparison.Ordinal);
            }

            public static bool IsImplicitTypeCasting(TypeInfo typeInfo)
            {
                return !SymbolEqualityComparer.Default.Equals(typeInfo.Type, typeInfo.ConvertedType);
            }

            public static ExpressionSyntax RemoveConfigureAwait(ExpressionSyntax expression)
            {
                if (expression is InvocationExpressionSyntax invoc &&
                    invoc.Expression is MemberAccessExpressionSyntax expr &&
                    string.Equals(expr.Name.Identifier.ValueText, "ConfigureAwait", StringComparison.Ordinal))
                {
                    return expr.Expression;
                }

                return expression;
            }
        }
    }
}
