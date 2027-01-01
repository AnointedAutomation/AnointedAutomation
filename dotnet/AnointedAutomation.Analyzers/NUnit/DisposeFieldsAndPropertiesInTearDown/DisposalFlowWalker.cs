// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/DisposeFieldsAndPropertiesInTearDown/DisposeFieldsAndPropertiesInTearDownAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.NUnit.DisposeFieldsInTearDown
{
    internal sealed class DisposalParameters
    {
        private readonly INamedTypeSymbol type;
        private readonly ImmutableHashSet<string> disposeMethods;
        private readonly HashSet<string> names;
        private readonly HashSet<IMethodSymbol> visitedMethods = new(SymbolEqualityComparer.Default);

        public DisposalParameters(SemanticModel model, INamedTypeSymbol type, ImmutableHashSet<string> disposeMethods, HashSet<string> names)
        {
            this.Model = model;
            this.type = type;
            this.disposeMethods = disposeMethods;
            this.names = names;
        }

        public SemanticModel Model { get; }

        public bool IsLocalMethodCall(
            InvocationExpressionSyntax invocationExpression,
            out IMethodSymbol? calledMethod)
        {
            if (this.Model.SyntaxTree != invocationExpression.SyntaxTree)
            {
                calledMethod = null;
                return false;
            }

            calledMethod = this.Model.GetSymbolInfo(invocationExpression).Symbol as IMethodSymbol;
            return calledMethod != null &&
                SymbolEqualityComparer.Default.Equals(calledMethod.ContainingType, this.type);
        }

        public void ResetMethodCallVisits() => this.visitedMethods.Clear();

        public bool IsLocalNotYetVisitedMethodCall(
            InvocationExpressionSyntax invocationExpression,
            out IMethodSymbol? calledMethod)
        {
            return this.IsLocalMethodCall(invocationExpression, out calledMethod) &&
                   calledMethod != null &&
                   this.visitedMethods.Add(calledMethod);
        }

        public bool IsDisposalOf(
            InvocationExpressionSyntax invocationExpression,
            ExpressionSyntax? conditionalTarget,
            out string? symbol)
        {
            symbol = null;
            SeparatedSyntaxList<ArgumentSyntax> arguments = invocationExpression.ArgumentList.Arguments;
            if (arguments.Count > 1)
            {
                return false;
            }

            SimpleNameSyntax? calledMethod = GetCalledMethod(invocationExpression.Expression, out ExpressionSyntax? target);
            if (calledMethod == null || !this.IsDisposeMethod(calledMethod))
            {
                return false;
            }

            symbol = GetDisposedSymbol(arguments, target, conditionalTarget);
            return symbol != null && this.HasSymbolFor(symbol);
        }

        private static string? GetDisposedSymbol(
            SeparatedSyntaxList<ArgumentSyntax> arguments,
            ExpressionSyntax? target,
            ExpressionSyntax? conditionalTarget)
        {
            if (arguments.Count == 0)
            {
                // This must be `disposable(?).DisposeMethod()`
                ExpressionSyntax? targetExpression = target != null ? target : conditionalTarget;
                return targetExpression == null ? null : DisposalFlowWalker.GetIdentifier(targetExpression);
            }

            if (arguments.Count == 1)
            {
                // This must be a `(factory.)DisposeMethod(disposable)`
                return DisposalFlowWalker.GetIdentifier(arguments[0].Expression);
            }

            return null;
        }

        public bool HasSymbolFor(string name) => this.names.Contains(name);

        public bool IsDisposeMethod(SimpleNameSyntax name) => this.disposeMethods.Contains(name.Identifier.Text);

        public DisposalParameters With(string name) => new(this.Model, this.type, this.disposeMethods, new HashSet<string>() { name });

        private static SimpleNameSyntax? GetCalledMethod(ExpressionSyntax expression, out ExpressionSyntax? target)
        {
            // Get the called method name.
            if (expression is MemberAccessExpressionSyntax memberAccessExpression)
            {
                target = memberAccessExpression.Expression is ThisExpressionSyntax ? null : memberAccessExpression.Expression;
                return memberAccessExpression.Name;
            }
            else if (expression is SimpleNameSyntax simpleName)
            {
                target = null;
                return simpleName;
            }
            else if (expression is MemberBindingExpressionSyntax memberBindingExpression)
            {
                target = null;
                return memberBindingExpression.Name;
            }
            else
            {
                target = null;
                return null;
            }
        }
    }

    internal static class DisposalFlowWalker
    {
        // Types that even though they are IDisposable, don't need to be Disposed.
        private static readonly ImmutableHashSet<string> DisposableTypeNotRequiringToBeDisposed = ImmutableHashSet.Create(
            "System.Threading.Tasks.Task",
            "System.IO.MemoryStream",
            "System.IO.StringReader");

        #region AssignedIn

        public static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, IEnumerable<IMethodSymbol> methods)
        {
            parameters.ResetMethodCallVisits();
            foreach (IMethodSymbol method in methods)
            {
                AssignedIn(parameters, assignments, method);
            }
        }

        private static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, IMethodSymbol symbol)
        {
            SyntaxNode? syntaxNode = GetDeclaringSyntax(symbol);

            if (syntaxNode is BaseMethodDeclarationSyntax method)
            {
                AssignedIn(parameters, assignments, method.ExpressionBody, method.Body);
            }
            else if (syntaxNode is LocalFunctionStatementSyntax localFunction)
            {
                AssignedIn(parameters, assignments, localFunction.ExpressionBody, localFunction.Body);
            }
        }

        private static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, ArrowExpressionClauseSyntax? expressionBody, BlockSyntax? block)
        {
            if (expressionBody != null)
            {
                AssignedIn(parameters, assignments, expressionBody.Expression);
            }
            else if (block != null)
            {
                AssignedIn(parameters, assignments, block);
            }
        }

        private static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, ExpressionSyntax expression)
        {
            expression = UnwrapAwaitExpression(expression);

            if (expression is AssignmentExpressionSyntax assignmentExpression)
            {
                AssignedInAssignment(parameters, assignments, assignmentExpression);
            }
            else if (expression is InvocationExpressionSyntax invocationExpression)
            {
                AssignedInInvocation(parameters, assignments, invocationExpression);
            }
        }

        private static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, StatementSyntax statement)
        {
            switch (statement)
            {
                case ExpressionStatementSyntax expressionStatement:
                    AssignedIn(parameters, assignments, expressionStatement.Expression);
                    break;

                case IfStatementSyntax ifStatement:
                    AssignedInIfStatement(parameters, assignments, ifStatement);
                    break;

                case BlockSyntax block:
                    AssignedIn(parameters, assignments, block.Statements);
                    break;

                case SwitchStatementSyntax switchStatement:
                    AssignedInSwitchStatement(parameters, assignments, switchStatement);
                    break;

                case TryStatementSyntax tryStatement:
                    AssignedInTryStatement(parameters, assignments, tryStatement);
                    break;

                case UsingStatementSyntax usingStatement:
                    AssignedIn(parameters, assignments, usingStatement.Statement);
                    break;

                default:
                    // Anything assigned in a loop is bad as it overrides previous assignments.
                    break;
            }
        }

        private static void AssignedIn(DisposalParameters parameters, HashSet<string> assignments, SyntaxList<StatementSyntax> statements)
        {
            foreach (StatementSyntax statement in statements)
            {
                AssignedIn(parameters, assignments, statement);
            }
        }

        private static void AssignedInIfStatement(
            DisposalParameters parameters,
            HashSet<string> assignments,
            IfStatementSyntax ifStatement)
        {
            // We don't care about the condition
            AssignedIn(parameters, assignments, ifStatement.Statement);
            if (ifStatement.Else != null)
            {
                AssignedIn(parameters, assignments, ifStatement.Else.Statement);
            }
        }

        private static void AssignedInSwitchStatement(
            DisposalParameters parameters,
            HashSet<string> assignments,
            SwitchStatementSyntax switchStatement)
        {
            foreach (SyntaxList<StatementSyntax> caseStatements in switchStatement.Sections.Select(x => x.Statements))
            {
                AssignedIn(parameters, assignments, caseStatements);
            }
        }

        private static void AssignedInTryStatement(
            DisposalParameters parameters,
            HashSet<string> assignments,
            TryStatementSyntax tryStatement)
        {
            AssignedIn(parameters, assignments, tryStatement.Block);
            if (tryStatement.Finally != null)
            {
                AssignedIn(parameters, assignments, tryStatement.Finally.Block);
            }
        }

        private static void AssignedInAssignment(
            DisposalParameters parameters,
            HashSet<string> assignments,
            AssignmentExpressionSyntax assignmentExpression)
        {
            // We only deal with simple assignments, not tuple or deconstruct
            string? name = GetIdentifier(assignmentExpression.Left);
            if (name != null
                && parameters.HasSymbolFor(name)
                && NeedsDisposal(parameters.Model, assignmentExpression.Right))
            {
                assignments.Add(name);
            }
        }

        private static void AssignedInInvocation(
            DisposalParameters parameters,
            HashSet<string> assignments,
            InvocationExpressionSyntax invocationExpression)
        {
            if (invocationExpression.Expression is MemberAccessExpressionSyntax memberAccessExpression &&
                memberAccessExpression.Expression is InvocationExpressionSyntax awaitedInvocationExpression &&
                string.Equals(memberAccessExpression.Name.Identifier.Text, "Wait", StringComparison.Ordinal))
            {
                invocationExpression = awaitedInvocationExpression;
            }

            string? method = GetIdentifier(invocationExpression.Expression);
            if (method != null
                && parameters.IsLocalNotYetVisitedMethodCall(invocationExpression, out IMethodSymbol? calledMethod)
                && calledMethod != null)
            {
                // We are calling a local method on our class, keep looking for assignments.
                AssignedIn(parameters, assignments, calledMethod);
            }
        }

        #endregion

        #region DisposedIn

        public static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, IEnumerable<IMethodSymbol> methods)
        {
            parameters.ResetMethodCallVisits();
            foreach (IMethodSymbol method in methods)
            {
                DisposedIn(parameters, disposals, method);
            }
        }

        private static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, IMethodSymbol symbol)
        {
            SyntaxNode? syntaxNode = GetDeclaringSyntax(symbol);

            if (syntaxNode is MethodDeclarationSyntax method)
            {
                DisposedIn(parameters, disposals, method.ExpressionBody, method.Body);
            }
            else if (syntaxNode is LocalFunctionStatementSyntax localFunction)
            {
                DisposedIn(parameters, disposals, localFunction.ExpressionBody, localFunction.Body);
            }
        }

        private static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, ArrowExpressionClauseSyntax? expressionBody, BlockSyntax? block)
        {
            if (expressionBody != null)
            {
                DisposedIn(parameters, disposals, expressionBody.Expression);
            }
            else if (block != null)
            {
                DisposedIn(parameters, disposals, block);
            }
        }

        private static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, ExpressionSyntax expression)
        {
            expression = UnwrapAwaitExpression(expression);

            if (expression is InvocationExpressionSyntax invocationExpression)
            {
                DisposedInInvocation(parameters, disposals, invocationExpression);
            }
            else if (expression is ConditionalAccessExpressionSyntax conditionalAccessExpression)
            {
                DisposedInConditionalInvocation(parameters, disposals, conditionalAccessExpression);
            }
        }

        private static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, StatementSyntax statement)
        {
            switch (statement)
            {
                case ExpressionStatementSyntax expressionStatement:
                    DisposedIn(parameters, disposals, expressionStatement.Expression);
                    break;

                case IfStatementSyntax ifStatement:
                    DisposedInIfStatement(parameters, disposals, ifStatement);
                    break;

                case BlockSyntax block:
                    DisposedIn(parameters, disposals, block.Statements);
                    break;

                case SwitchStatementSyntax switchStatement:
                    DisposedInSwitchStatement(parameters, disposals, switchStatement);
                    break;

                case TryStatementSyntax tryStatement:
                    DisposedInTryStatement(parameters, disposals, tryStatement);
                    break;

                case UsingStatementSyntax usingStatement:
                    // For completeness, but why would you Dispose additional fields in an unrelated Using statement?
                    DisposedIn(parameters, disposals, usingStatement.Statement);
                    break;

                default:
                    break;
            }
        }

        private static void DisposedIn(DisposalParameters parameters, HashSet<string> disposals, SyntaxList<StatementSyntax> statements)
        {
            foreach (StatementSyntax statement in statements)
            {
                DisposedIn(parameters, disposals, statement);
            }
        }

        private static void DisposedInIfStatement(
            DisposalParameters parameters,
            HashSet<string> disposals,
            IfStatementSyntax ifStatement)
        {
            // Check whether the condition captures a disposable field as a local variable and the body disposes it.
            if (TryGetDisposablePatternMember(ifStatement, parameters, out string member, out string variable))
            {
                HashSet<string> disposedSymbols = new();
                DisposedIn(parameters.With(variable), disposedSymbols, ifStatement.Statement);
                if (disposedSymbols.Contains(variable))
                {
                    disposals.Add(member);
                }
            }

            // In other cases we don't care about the condition
            DisposedIn(parameters, disposals, ifStatement.Statement);
            if (ifStatement.Else != null)
            {
                DisposedIn(parameters, disposals, ifStatement.Else.Statement);
            }
        }

        private static bool TryGetDisposablePatternMember(
            IfStatementSyntax ifStatement,
            DisposalParameters parameters,
            out string member,
            out string variable)
        {
            member = string.Empty;
            variable = string.Empty;

            if (ifStatement.Condition is not IsPatternExpressionSyntax isPatternExpression
                || isPatternExpression.Pattern is not DeclarationPatternSyntax declarationPattern
                || !IsDisposable(declarationPattern.Type)
                || declarationPattern.Designation is not SingleVariableDesignationSyntax singleVariableDesignation)
            {
                return false;
            }

            string? foundMember = GetIdentifier(isPatternExpression.Expression);
            if (foundMember == null || !parameters.HasSymbolFor(foundMember))
            {
                return false;
            }

            member = foundMember;
            variable = singleVariableDesignation.Identifier.Text;
            return true;
        }

        private static void DisposedInSwitchStatement(
            DisposalParameters parameters,
            HashSet<string> disposals,
            SwitchStatementSyntax switchStatement)
        {
            foreach (SyntaxList<StatementSyntax> caseStatements in switchStatement.Sections.Select(x => x.Statements))
            {
                DisposedIn(parameters, disposals, caseStatements);
            }
        }

        private static void DisposedInTryStatement(
            DisposalParameters parameters,
            HashSet<string> disposals,
            TryStatementSyntax tryStatement)
        {
            DisposedIn(parameters, disposals, tryStatement.Block);
            if (tryStatement.Finally != null)
            {
                DisposedIn(parameters, disposals, tryStatement.Finally.Block);
            }
        }

        private static void DisposedInInvocation(
            DisposalParameters parameters,
            HashSet<string> disposals,
            InvocationExpressionSyntax invocationExpression)
        {
            if (parameters.IsDisposalOf(invocationExpression, null, out string? disposedSymbol)
                && disposedSymbol != null)
            {
                disposals.Add(disposedSymbol);
            }
            else if (parameters.IsLocalNotYetVisitedMethodCall(invocationExpression, out IMethodSymbol? calledMethod)
                && calledMethod != null)
            {
                // We are calling a local method on our class, keep looking for disposals.
                DisposedIn(parameters, disposals, calledMethod);
            }
        }

        private static void DisposedInConditionalInvocation(
            DisposalParameters parameters,
            HashSet<string> disposals,
            ConditionalAccessExpressionSyntax conditionalAccessExpression)
        {
            if (conditionalAccessExpression.WhenNotNull is InvocationExpressionSyntax conditionalInvocationExpression
                && parameters.IsDisposalOf(conditionalInvocationExpression, conditionalAccessExpression.Expression, out string? disposedSymbol)
                && disposedSymbol != null)
            {
                disposals.Add(disposedSymbol);
            }
        }

        #endregion

        public static bool NeedsDisposal(SemanticModel model, ExpressionSyntax expression)
        {
            if (IsPossibleDisposableCreation(expression))
            {
                if (model.SyntaxTree != expression.SyntaxTree)
                {
                    // It might need it, but we cannot check it.
                    return false;
                }

                ITypeSymbol? instanceType = model.GetTypeInfo(expression).Type;
                return instanceType != null &&
                       instanceType.IsDisposable() &&
                       !IsDisposableTypeNotRequiringToBeDisposed(instanceType);
            }

            return false;
        }

        private static bool IsPossibleDisposableCreation(ExpressionSyntax expression)
        {
            if (expression is ObjectCreationExpressionSyntax)
            {
                return true;
            }

            if (expression is InvocationExpressionSyntax invocationExpression)
            {
                // Make one exemption, if the value is returned from a 'xxx.Add()' call.
                // It is then assumed that owner ship is transferred to that 'collection'.
                // This matches the (undocumented) CA2000 behaviour.
                // Although we don't actually check if the class implements ICollection.
                // https://github.com/dotnet/roslyn-analyzers/blob/main/src/Utilities/Compiler/Extensions/IMethodSymbolExtensions.cs#L465-L499
                return invocationExpression.Expression is not MemberAccessExpressionSyntax memberAccessExpression ||
                       !memberAccessExpression.Name.Identifier.Text.StartsWith("Add", StringComparison.Ordinal);
            }

            return false;
        }

        private static bool IsDisposableTypeNotRequiringToBeDisposed(ITypeSymbol typeSymbol)
        {
            return DisposableTypeNotRequiringToBeDisposed.Contains(typeSymbol.GetFullMetadataName());
        }

        private static SyntaxNode? GetDeclaringSyntax(IMethodSymbol symbol)
        {
            SyntaxReference? reference = symbol.DeclaringSyntaxReferences.FirstOrDefault();
            return reference == null ? null : reference.GetSyntax();
        }

        private static ExpressionSyntax UnwrapAwaitExpression(ExpressionSyntax expression)
        {
            if (expression is AwaitExpressionSyntax awaitExpression)
            {
                expression = awaitExpression.Expression;
                if (expression is InvocationExpressionSyntax awaitInvocationExpression &&
                    awaitInvocationExpression.Expression is MemberAccessExpressionSyntax awaitMemberAccessExpression &&
                    string.Equals(awaitMemberAccessExpression.Name.Identifier.Text, "ConfigureAwait", StringComparison.Ordinal))
                {
                    expression = awaitMemberAccessExpression.Expression;
                }
            }

            return expression;
        }

        public static string? GetIdentifier(ExpressionSyntax expression)
        {
            // Account for 'Release(field!)'
            if (expression is PostfixUnaryExpressionSyntax postfixUnaryExpression &&
                postfixUnaryExpression.IsKind(SyntaxKind.SuppressNullableWarningExpression))
            {
                expression = postfixUnaryExpression.Operand;
            }

            string? simpleIdentifier = GetSimpleIdentifier(expression);
            if (simpleIdentifier != null)
            {
                return simpleIdentifier;
            }

            return GetCastIdentifier(expression);
        }

        private static string? GetSimpleIdentifier(ExpressionSyntax expression)
        {
            if (expression is IdentifierNameSyntax identifierName)
            {
                return identifierName.Identifier.Text;
            }

            if (expression is MemberAccessExpressionSyntax memberAccessExpression &&
                memberAccessExpression.Expression is ThisExpressionSyntax)
            {
                return memberAccessExpression.Name.Identifier.Text;
            }

            return null;
        }

        private static string? GetCastIdentifier(ExpressionSyntax expression)
        {
            // considering cast to I(Async)Disposable, e.g. in case of explicit interface implementation of IDisposable.Dispose()
            // or in case of 'as IDisposable' or 'as IAsyncDisposable'
            if (expression is not ParenthesizedExpressionSyntax parenthesizedExpression)
            {
                return null;
            }

            IdentifierNameSyntax? memberIdentifierName = null;
            ExpressionSyntax? typeExpression = null;

            if (parenthesizedExpression.Expression is CastExpressionSyntax castExpression)
            {
                memberIdentifierName = castExpression.Expression as IdentifierNameSyntax;
                typeExpression = castExpression.Type;
            }
            else if (parenthesizedExpression.Expression is BinaryExpressionSyntax binaryExpression &&
                binaryExpression.IsKind(SyntaxKind.AsExpression))
            {
                memberIdentifierName = binaryExpression.Left as IdentifierNameSyntax;
                typeExpression = binaryExpression.Right;
            }

            if (memberIdentifierName != null &&
                typeExpression != null &&
                IsDisposable(typeExpression))
            {
                return memberIdentifierName.Identifier.Text;
            }

            return null;
        }

        private static bool IsDisposable(ExpressionSyntax typeExpression)
        {
            IdentifierNameSyntax? typeIdentifierName = null;

            if (typeExpression is QualifiedNameSyntax qualifiedNameSyntax &&
                qualifiedNameSyntax.Left is IdentifierNameSyntax systemName &&
                string.Equals(systemName.Identifier.Text, "System", StringComparison.Ordinal))
            {
                typeIdentifierName = qualifiedNameSyntax.Right as IdentifierNameSyntax;
            }
            else if (typeExpression is IdentifierNameSyntax identifierNameSyntax)
            {
                typeIdentifierName = identifierNameSyntax;
            }

            if (typeIdentifierName != null &&
                (string.Equals(typeIdentifierName.Identifier.Text, "IDisposable", StringComparison.Ordinal) ||
                 string.Equals(typeIdentifierName.Identifier.Text, "IAsyncDisposable", StringComparison.Ordinal)))
            {
                return true;
            }

            return false;
        }
    }
}
