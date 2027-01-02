// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Ownership.Analyzers.Flow
{
    /// <summary>
    /// Shared flow engine that tracks owned resources through a method body.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {
        private const string OwnershipNamespace = "AnointedAutomation.Ownership";
        private const string OwnerTypeName = "Owner";
        private const string ReturnsOwnershipAttribute = "ReturnsOwnershipAttribute";
        private const string TransfersOwnershipAttribute = "TransfersOwnershipAttribute";

        /// <summary>
        /// Analyzes the ownership flow through a method body.
        /// </summary>
        /// <param name="methodDeclaration">The method declaration to analyze.</param>
        /// <param name="methodSymbol">The symbol of the method.</param>
        /// <param name="semanticModel">The semantic model for the method.</param>
        /// <param name="cancellationToken">A token to cancel the analysis.</param>
        /// <returns>The ownership flow result.</returns>
        public static OwnershipFlowResult AnalyzeMethod(
            MethodDeclarationSyntax methodDeclaration,
            IMethodSymbol methodSymbol,
            SemanticModel semanticModel,
            CancellationToken cancellationToken)
        {
            OwnershipFlowResult result = new OwnershipFlowResult();
            if (methodDeclaration.Body == null)
            {
                return result;
            }

            FlowContext context = new FlowContext(result, methodSymbol, semanticModel, cancellationToken);

            foreach (IParameterSymbol parameter in methodSymbol.Parameters.Where(
                parameter => IsOwnerType(parameter.Type) && HasOwnershipAttribute(parameter, TransfersOwnershipAttribute)))
            {
                context.Track(parameter, parameter.Locations.Length > 0 ? parameter.Locations[0] : methodDeclaration.GetLocation());
            }

            AnalyzeBlock(methodDeclaration.Body, context);

            foreach (TrackedOwner tracked in context.TrackedOwners.Where(
                tracked =>
                {
                    OwnershipState state;
                    if (!context.TryGetState(tracked.Symbol, out state))
                    {
                        return false;
                    }

                    return (state & OwnershipState.Live) != OwnershipState.None
                        && (state & OwnershipState.Moved) == OwnershipState.None;
                }))
            {
                result.AddFinding(OwnershipDiagnosticIds.AbandonedOwner, tracked.Location);
            }

            return result;
        }

        private static void AnalyzeBlock(BlockSyntax block, FlowContext context)
        {
            List<ISymbol> usingLocals = new List<ISymbol>();
            foreach (StatementSyntax statement in block.Statements)
            {
                AnalyzeStatement(statement, context, usingLocals);
            }

            foreach (ISymbol symbol in usingLocals)
            {
                context.SetState(symbol, OwnershipState.Released);
            }
        }

        private static bool AnalyzeControlStatement(StatementSyntax statement, FlowContext context)
        {
            IfStatementSyntax? ifStatement = statement as IfStatementSyntax;
            if (ifStatement != null)
            {
                AnalyzeIfStatement(ifStatement, context);
                return true;
            }

            UsingStatementSyntax? usingStatement = statement as UsingStatementSyntax;
            if (usingStatement != null)
            {
                AnalyzeUsingStatement(usingStatement, context);
                return true;
            }

            TryStatementSyntax? tryStatement = statement as TryStatementSyntax;
            if (tryStatement != null)
            {
                AnalyzeTryStatement(tryStatement, context);
                return true;
            }

            SwitchStatementSyntax? switchStatement = statement as SwitchStatementSyntax;
            if (switchStatement != null)
            {
                AnalyzeSwitchStatement(switchStatement, context);
                return true;
            }

            return false;
        }

        private static void AnalyzeDispose(ISymbol receiver, InvocationExpressionSyntax invocation, FlowContext context)
        {
            OwnershipState state;
            if (!context.TryGetState(receiver, out state))
            {
                return;
            }

            if ((state & OwnershipState.Released) != OwnershipState.None)
            {
                context.Result.AddFinding(OwnershipDiagnosticIds.DoubleRelease, invocation.GetLocation());
            }

            context.SetState(receiver, OwnershipState.Released);
        }

        private static void AnalyzeExpression(ExpressionSyntax expression, FlowContext context)
        {
            InvocationExpressionSyntax? invocation = expression as InvocationExpressionSyntax;
            if (invocation != null)
            {
                if (AnalyzeOwnershipInvocation(invocation, context))
                {
                    return;
                }

                CheckExpressionUses(invocation, context);
                HandleTransfers(invocation, context);
                return;
            }

            CheckExpressionUses(expression, context);
        }

        private static void AnalyzeForEachStatement(ForEachStatementSyntax forEachStatement, FlowContext context)
        {
            AnalyzeExpression(forEachStatement.Expression, context);
            AnalyzeStatement(forEachStatement.Statement, context, null);
        }

        private static void AnalyzeForStatement(ForStatementSyntax forStatement, FlowContext context)
        {
            if (forStatement.Declaration != null)
            {
                foreach (EqualsValueClauseSyntax initializer in forStatement.Declaration.Variables
                    .Select(variable => variable.Initializer)
                    .OfType<EqualsValueClauseSyntax>())
                {
                    AnalyzeExpression(initializer.Value, context);
                }
            }

            foreach (ExpressionSyntax initializer in forStatement.Initializers)
            {
                AnalyzeExpression(initializer, context);
            }

            if (forStatement.Condition != null)
            {
                AnalyzeExpression(forStatement.Condition, context);
            }

            AnalyzeStatement(forStatement.Statement, context, null);

            foreach (ExpressionSyntax incrementor in forStatement.Incrementors)
            {
                AnalyzeExpression(incrementor, context);
            }
        }

        private static void AnalyzeIfStatement(IfStatementSyntax ifStatement, FlowContext context)
        {
            AnalyzeExpression(ifStatement.Condition, context);

            FlowContext trueContext = context.Clone();
            AnalyzeStatement(ifStatement.Statement, trueContext, null);
            context.MergeFrom(trueContext);

            if (ifStatement.Else != null)
            {
                FlowContext elseContext = context.Clone();
                AnalyzeStatement(ifStatement.Else.Statement, elseContext, null);
                context.MergeFrom(elseContext);
            }
        }

        private static void AnalyzeLocalDeclaration(
            LocalDeclarationStatementSyntax declaration,
            FlowContext context,
            List<ISymbol>? usingLocals)
        {
            bool isUsing = declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword);

            foreach (VariableDeclaratorSyntax variable in declaration.Declaration.Variables)
            {
                Location location = variable.Initializer != null ? variable.Initializer.Value.GetLocation() : variable.GetLocation();
                TrackLocalDeclaration(variable, context, isUsing, usingLocals, location);
            }
        }

        private static bool AnalyzeLoopStatement(StatementSyntax statement, FlowContext context)
        {
            WhileStatementSyntax? whileStatement = statement as WhileStatementSyntax;
            if (whileStatement != null)
            {
                AnalyzeWhileStatement(whileStatement, context);
                return true;
            }

            DoStatementSyntax? doStatement = statement as DoStatementSyntax;
            if (doStatement != null)
            {
                AnalyzeStatement(doStatement.Statement, context, null);
                AnalyzeExpression(doStatement.Condition, context);
                return true;
            }

            ForStatementSyntax? forStatement = statement as ForStatementSyntax;
            if (forStatement != null)
            {
                AnalyzeForStatement(forStatement, context);
                return true;
            }

            ForEachStatementSyntax? forEachStatement = statement as ForEachStatementSyntax;
            if (forEachStatement != null)
            {
                AnalyzeForEachStatement(forEachStatement, context);
                return true;
            }

            return false;
        }

        private static void AnalyzeMove(ISymbol receiver, InvocationExpressionSyntax invocation, FlowContext context)
        {
            OwnershipState state;
            if (!context.TryGetState(receiver, out state))
            {
                return;
            }

            if ((state & OwnershipState.Released) != OwnershipState.None)
            {
                context.Result.AddFinding(OwnershipDiagnosticIds.UseAfterRelease, invocation.GetLocation());
                return;
            }

            if ((state & OwnershipState.Moved) != OwnershipState.None)
            {
                context.Result.AddFinding(OwnershipDiagnosticIds.UseAfterMove, invocation.GetLocation());
                return;
            }

            context.SetState(receiver, OwnershipState.Moved);
        }

        private static bool AnalyzeOwnershipInvocation(InvocationExpressionSyntax invocation, FlowContext context)
        {
            MemberAccessExpressionSyntax? memberAccess = invocation.Expression as MemberAccessExpressionSyntax;
            if (memberAccess == null)
            {
                return false;
            }

            IdentifierNameSyntax? receiver = memberAccess.Expression as IdentifierNameSyntax;
            if (receiver == null)
            {
                return false;
            }

            ISymbol? receiverSymbol = context.ResolveIdentifier(receiver);
            if (receiverSymbol == null || !context.IsTracked(receiverSymbol))
            {
                return false;
            }

            string methodName = memberAccess.Name.Identifier.Text;
            if (string.Equals(methodName, "Dispose", StringComparison.Ordinal))
            {
                AnalyzeDispose(receiverSymbol, invocation, context);
                return true;
            }

            if (string.Equals(methodName, "Move", StringComparison.Ordinal))
            {
                AnalyzeMove(receiverSymbol, invocation, context);
                return true;
            }

            return false;
        }

        private static void AnalyzeReturnStatement(ReturnStatementSyntax returnStatement, FlowContext context)
        {
            if (returnStatement.Expression == null)
            {
                return;
            }

            CheckExpressionUses(returnStatement.Expression, context);

            if (!HasOwnershipAttribute(context.Method, ReturnsOwnershipAttribute))
            {
                return;
            }

            IdentifierNameSyntax? identifier = returnStatement.Expression as IdentifierNameSyntax;
            if (identifier == null)
            {
                return;
            }

            ISymbol? symbol = context.ResolveIdentifier(identifier);
            if (symbol == null)
            {
                return;
            }

            OwnershipState state;
            if (context.TryGetState(symbol, out state) && (state & OwnershipState.Released) == OwnershipState.None)
            {
                context.SetState(symbol, OwnershipState.Moved);
            }
        }

        private static bool AnalyzeSimpleStatement(
            StatementSyntax statement,
            FlowContext context,
            List<ISymbol>? usingLocals)
        {
            BlockSyntax? block = statement as BlockSyntax;
            if (block != null)
            {
                AnalyzeBlock(block, context);
                return true;
            }

            LocalDeclarationStatementSyntax? localDeclaration = statement as LocalDeclarationStatementSyntax;
            if (localDeclaration != null)
            {
                AnalyzeLocalDeclaration(localDeclaration, context, usingLocals);
                return true;
            }

            ExpressionStatementSyntax? expressionStatement = statement as ExpressionStatementSyntax;
            if (expressionStatement != null)
            {
                AnalyzeExpression(expressionStatement.Expression, context);
                return true;
            }

            ReturnStatementSyntax? returnStatement = statement as ReturnStatementSyntax;
            if (returnStatement != null)
            {
                AnalyzeReturnStatement(returnStatement, context);
                return true;
            }

            return false;
        }

        private static void AnalyzeStatement(StatementSyntax statement, FlowContext context, List<ISymbol>? usingLocals)
        {
            if (AnalyzeSimpleStatement(statement, context, usingLocals))
            {
                return;
            }

            if (AnalyzeControlStatement(statement, context))
            {
                return;
            }

            if (AnalyzeLoopStatement(statement, context))
            {
                return;
            }

            CheckExpressionUses(statement, context);
        }

        private static void AnalyzeSwitchStatement(SwitchStatementSyntax switchStatement, FlowContext context)
        {
            AnalyzeExpression(switchStatement.Expression, context);
            foreach (SwitchSectionSyntax section in switchStatement.Sections)
            {
                foreach (StatementSyntax sectionStatement in section.Statements)
                {
                    AnalyzeStatement(sectionStatement, context, null);
                }
            }
        }

        private static void AnalyzeTryStatement(TryStatementSyntax tryStatement, FlowContext context)
        {
            AnalyzeBlock(tryStatement.Block, context);
            foreach (CatchClauseSyntax catchClause in tryStatement.Catches)
            {
                AnalyzeBlock(catchClause.Block, context);
            }

            if (tryStatement.Finally != null)
            {
                AnalyzeBlock(tryStatement.Finally.Block, context);
            }
        }

        private static void AnalyzeUsingStatement(UsingStatementSyntax usingStatement, FlowContext context)
        {
            List<ISymbol> usingLocals = new List<ISymbol>();
            if (usingStatement.Declaration != null)
            {
                CollectUsingDeclaration(usingStatement.Declaration, context, usingLocals);
            }

            if (usingStatement.Expression != null)
            {
                CollectUsingExpression(usingStatement.Expression, context, usingLocals);
            }

            AnalyzeStatement(usingStatement.Statement, context, null);

            foreach (ISymbol symbol in usingLocals)
            {
                context.SetState(symbol, OwnershipState.Released);
            }
        }

        private static void AnalyzeWhileStatement(WhileStatementSyntax whileStatement, FlowContext context)
        {
            AnalyzeExpression(whileStatement.Condition, context);
            AnalyzeStatement(whileStatement.Statement, context, null);
        }

        private static void CheckExpressionUses(SyntaxNode node, FlowContext context)
        {
            foreach (IdentifierNameSyntax identifier in node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            {
                ISymbol? symbol = context.ResolveIdentifier(identifier);
                if (symbol == null || !context.IsTracked(symbol))
                {
                    continue;
                }

                OwnershipState state;
                if (!context.TryGetState(symbol, out state))
                {
                    continue;
                }

                if ((state & OwnershipState.Moved) != OwnershipState.None)
                {
                    context.Result.AddFinding(OwnershipDiagnosticIds.UseAfterMove, identifier.GetLocation());
                }
                else if ((state & OwnershipState.Released) != OwnershipState.None)
                {
                    context.Result.AddFinding(OwnershipDiagnosticIds.UseAfterRelease, identifier.GetLocation());
                }
            }
        }

        private static void CollectUsingDeclaration(
            VariableDeclarationSyntax declaration,
            FlowContext context,
            List<ISymbol> usingLocals)
        {
            foreach (VariableDeclaratorSyntax variable in declaration.Variables)
            {
                Location location = variable.Initializer != null ? variable.Initializer.Value.GetLocation() : variable.GetLocation();
                TrackLocalDeclaration(variable, context, true, usingLocals, location);
            }
        }

        private static void CollectUsingExpression(
            ExpressionSyntax expression,
            FlowContext context,
            List<ISymbol> usingLocals)
        {
            AnalyzeExpression(expression, context);
            IdentifierNameSyntax? identifier = expression as IdentifierNameSyntax;
            if (identifier == null)
            {
                return;
            }

            ISymbol? symbol = context.ResolveIdentifier(identifier);
            if (symbol != null && context.IsTracked(symbol))
            {
                usingLocals.Add(symbol);
            }
        }

        private static IParameterSymbol? FindParameter(IMethodSymbol method, ArgumentSyntax argument, int position)
        {
            if (argument.NameColon != null)
            {
                string name = argument.NameColon.Name.Identifier.Text;
                return method.Parameters.FirstOrDefault(parameter => string.Equals(parameter.Name, name, StringComparison.Ordinal));
            }

            if (position < method.Parameters.Length)
            {
                return method.Parameters[position];
            }

            return null;
        }

        private static void HandleTransfers(InvocationExpressionSyntax invocation, FlowContext context)
        {
            IMethodSymbol? targetMethod = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol;
            if (targetMethod == null)
            {
                return;
            }

            for (int index = 0; index < invocation.ArgumentList.Arguments.Count; index++)
            {
                ArgumentSyntax argument = invocation.ArgumentList.Arguments[index];
                IParameterSymbol? parameter = FindParameter(targetMethod, argument, index);
                if (parameter == null || !HasOwnershipAttribute(parameter, TransfersOwnershipAttribute))
                {
                    continue;
                }

                IdentifierNameSyntax? identifier = argument.Expression as IdentifierNameSyntax;
                if (identifier == null)
                {
                    continue;
                }

                ISymbol? symbol = context.ResolveIdentifier(identifier);
                if (symbol == null)
                {
                    continue;
                }

                OwnershipState state;
                if (context.TryGetState(symbol, out state) && (state & OwnershipState.Released) == OwnershipState.None)
                {
                    context.SetState(symbol, OwnershipState.Moved);
                }
            }
        }

        private static bool HasOwnershipAttribute(ISymbol symbol, string attributeName)
        {
            return symbol.GetAttributes()
                .Select(attribute => attribute.AttributeClass)
                .Any(attributeClass => IsOwnershipAttribute(attributeClass, attributeName));
        }

        private static bool IsOwnershipAttribute(INamedTypeSymbol? attributeClass, string attributeName)
        {
            if (attributeClass == null)
            {
                return false;
            }

            INamespaceSymbol? containingNamespace = attributeClass.ContainingNamespace;
            if (containingNamespace == null)
            {
                return false;
            }

            return string.Equals(attributeClass.Name, attributeName, StringComparison.Ordinal)
                && string.Equals(containingNamespace.ToDisplayString(), OwnershipNamespace, StringComparison.Ordinal);
        }

        private static bool IsOwnerType(ITypeSymbol? type)
        {
            INamedTypeSymbol? named = type as INamedTypeSymbol;
            if (named == null)
            {
                return false;
            }

            INamedTypeSymbol definition = named.OriginalDefinition;
            if (!string.Equals(definition.Name, OwnerTypeName, StringComparison.Ordinal) || definition.Arity != 1)
            {
                return false;
            }

            INamespaceSymbol? containingNamespace = definition.ContainingNamespace;
            if (containingNamespace == null)
            {
                return false;
            }

            return string.Equals(containingNamespace.ToDisplayString(), OwnershipNamespace, StringComparison.Ordinal);
        }

        private static void TrackLocalDeclaration(
            VariableDeclaratorSyntax variable,
            FlowContext context,
            bool isUsing,
            List<ISymbol>? usingLocals,
            Location location)
        {
            if (variable.Initializer != null)
            {
                AnalyzeExpression(variable.Initializer.Value, context);
            }

            ILocalSymbol? local = context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken) as ILocalSymbol;
            if (local == null || !IsOwnerType(local.Type))
            {
                return;
            }

            context.Track(local, location);

            if (isUsing)
            {
                if (usingLocals != null)
                {
                    usingLocals.Add(local);
                }
                else
                {
                    context.SetState(local, OwnershipState.Released);
                }
            }
        }

        private sealed class FlowContext
        {
            private readonly Dictionary<ISymbol, OwnershipState> states =
                new Dictionary<ISymbol, OwnershipState>(SymbolEqualityComparer.Default);

            public FlowContext(
                OwnershipFlowResult result,
                IMethodSymbol method,
                SemanticModel semanticModel,
                CancellationToken cancellationToken)
            {
                Result = result;
                Method = method;
                SemanticModel = semanticModel;
                CancellationToken = cancellationToken;
            }

            public CancellationToken CancellationToken { get; }

            public IMethodSymbol Method { get; }

            public OwnershipFlowResult Result { get; }

            public SemanticModel SemanticModel { get; }

            public List<TrackedOwner> TrackedOwners { get; } = new List<TrackedOwner>();

            public FlowContext Clone()
            {
                FlowContext clone = new FlowContext(Result, Method, SemanticModel, CancellationToken);
                foreach (KeyValuePair<ISymbol, OwnershipState> entry in states)
                {
                    clone.states.Add(entry.Key, entry.Value);
                }
                return clone;
            }

            public bool IsTracked(ISymbol symbol)
            {
                return states.ContainsKey(symbol);
            }

            public void MergeFrom(FlowContext other)
            {
                foreach (KeyValuePair<ISymbol, OwnershipState> entry in other.states)
                {
                    if (states.TryGetValue(entry.Key, out OwnershipState current))
                    {
                        states[entry.Key] = current | entry.Value;
                    }
                    else
                    {
                        states.Add(entry.Key, entry.Value);
                    }
                }

                TrackedOwners.AddRange(other.TrackedOwners.Where(
                    tracked => TrackedOwners.All(existing => !SymbolEqualityComparer.Default.Equals(existing.Symbol, tracked.Symbol))));
            }

            public ISymbol? ResolveIdentifier(IdentifierNameSyntax identifier)
            {
                return SemanticModel.GetSymbolInfo(identifier, CancellationToken).Symbol;
            }

            public void SetState(ISymbol symbol, OwnershipState state)
            {
                states[symbol] = state;
            }

            public void Track(ISymbol symbol, Location location)
            {
                if (states.ContainsKey(symbol))
                {
                    return;
                }

                states.Add(symbol, OwnershipState.Live);
                TrackedOwners.Add(new TrackedOwner(symbol, location));
            }

            public bool TryGetState(ISymbol symbol, out OwnershipState state)
            {
                return states.TryGetValue(symbol, out state);
            }
        }

        private sealed class TrackedOwner
        {
            public TrackedOwner(ISymbol symbol, Location location)
            {
                Symbol = symbol;
                Location = location;
            }

            public Location Location { get; }

            public ISymbol Symbol { get; }
        }
    }
}
