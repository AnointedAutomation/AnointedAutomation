// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/DiagnosticSuppressors/NonNullableFieldOrPropertyIsUninitializedSuppressor.cs, Copyright (c) NUnit Project, licensed under MIT. Modified by Anointed Automation: renamed to AA0302, adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

using BindingFlags = System.Reflection.BindingFlags;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0302: suppress CS8618 when a field or property is initialized in SetUp or OneTimeSetUp.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NonNullableFieldOrPropertyIsUninitializedSuppressor : DiagnosticSuppressor
    {
        private static readonly SuppressionDescriptor NullableFieldOrPropertyInitializedInSetUp = new SuppressionDescriptor(
            id: DiagnosticIds.Rule302,
            suppressedDiagnosticId: "CS8618",
            justification: "Field/Property is initialized in SetUp or OneTimeSetUp method");

        /// <summary>
        /// Gets the suppressions this suppressor can report.
        /// </summary>
        public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        {
            get { return ImmutableArray.Create(NullableFieldOrPropertyInitializedInSetUp); }
        }

        /// <summary>
        /// Suppresses CS8618 for a field or property assigned by a setup method.
        /// </summary>
        /// <param name="context">The suppression context.</param>
        public override void ReportSuppressions(SuppressionAnalysisContext context)
        {
            foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            {
                SyntaxTree? sourceTree = diagnostic.Location.SourceTree;
                if (sourceTree == null)
                {
                    continue;
                }

                SyntaxNode node = sourceTree.GetRoot(context.CancellationToken)
                    .FindNode(diagnostic.Location.SourceSpan);

                string fieldOrPropertyName;

                if (node is VariableDeclaratorSyntax variableDeclarator)
                {
                    fieldOrPropertyName = variableDeclarator.Identifier.Text;
                }
                else if (node is PropertyDeclarationSyntax propertyDeclaration)
                {
                    fieldOrPropertyName = propertyDeclaration.Identifier.Text;
                }
                else if (node is ConstructorDeclarationSyntax)
                {
                    IReadOnlyList<object?>? arguments = (IReadOnlyList<object?>?)diagnostic.GetType()
                        .GetProperty("Arguments", BindingFlags.NonPublic | BindingFlags.Instance)?
                        .GetValue(diagnostic);
                    if (arguments != null && arguments.Count == 2 && arguments[1] is string possibleFieldName)
                    {
                        fieldOrPropertyName = possibleFieldName;
                    }
                    else
                    {
                        continue;
                    }
                }
                else
                {
                    continue;
                }

                TypeDeclarationSyntax? typeDeclaration = node.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
                if (typeDeclaration == null)
                {
                    continue;
                }

                IEnumerable<FieldDeclarationSyntax> fieldDeclarations = typeDeclaration.Members.OfType<FieldDeclarationSyntax>();
                IEnumerable<PropertyDeclarationSyntax> propertyDeclarations = typeDeclaration.Members.OfType<PropertyDeclarationSyntax>();

                if (!fieldDeclarations.SelectMany(declaration => declaration.Declaration.Variables).Any(
                        variable => string.Equals(variable.Identifier.Text, fieldOrPropertyName, StringComparison.Ordinal))
                    && !propertyDeclarations.Any(
                        property => string.Equals(property.Identifier.Text, fieldOrPropertyName, StringComparison.Ordinal)))
                {
                    continue;
                }

                SemanticModel model = context.GetSemanticModel(sourceTree);

                AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(typeDeclaration.SyntaxTree);

                options.GetAdditionalSetUpTearDownMethods(
                    out ImmutableHashSet<string> additionalOneTimeSetUpMethods,
                    out _,
                    out ImmutableHashSet<string> additionalSetUpMethods,
                    out _);

                IEnumerable<MethodDeclarationSyntax> methods = typeDeclaration.Members.OfType<MethodDeclarationSyntax>();
                foreach (MethodDeclarationSyntax method in methods)
                {
                    IMethodSymbol? declaredMethod = model.GetDeclaredSymbol(method) as IMethodSymbol;
                    if (declaredMethod == null)
                    {
                        continue;
                    }

                    if ((declaredMethod.IsOverride
                            && (additionalSetUpMethods.Contains(declaredMethod.Name)
                                || additionalOneTimeSetUpMethods.Contains(declaredMethod.Name)))
                        || declaredMethod.HasAttribute(NUnitConstants.NameOfSetUpAttribute)
                        || declaredMethod.HasAttribute(NUnitConstants.NameOfOneTimeSetUpAttribute))
                    {
                        HashSet<SyntaxNode> visitedMethods = new HashSet<SyntaxNode>();
                        if (IsAssignedIn(model, typeDeclaration, visitedMethods, method.ExpressionBody, method.Body, fieldOrPropertyName))
                        {
                            context.ReportSuppression(Suppression.Create(NullableFieldOrPropertyInitializedInSetUp, diagnostic));
                        }
                    }
                }
            }
        }

        private static bool IsAssignedIn(
            SemanticModel model,
            TypeDeclarationSyntax typeDeclaration,
            HashSet<SyntaxNode> visitedMethods,
            ArrowExpressionClauseSyntax? expressionBody,
            BlockSyntax? block,
            string fieldOrPropertyName)
        {
            if (expressionBody != null)
            {
                return IsAssignedIn(model, typeDeclaration, visitedMethods, expressionBody.Expression, fieldOrPropertyName);
            }

            if (block != null)
            {
                return IsAssignedIn(model, typeDeclaration, visitedMethods, block, fieldOrPropertyName);
            }

            return false;
        }

        private static bool IsAssignedIn(
            SemanticModel model,
            TypeDeclarationSyntax typeDeclaration,
            HashSet<SyntaxNode> visitedMethods,
            StatementSyntax statement,
            string fieldOrPropertyName)
        {
            switch (statement)
            {
                case ExpressionStatementSyntax expressionStatement:
                    return IsAssignedIn(model, typeDeclaration, visitedMethods, expressionStatement.Expression, fieldOrPropertyName);

                case BlockSyntax block:
                    return IsAssignedIn(model, typeDeclaration, visitedMethods, block.Statements, fieldOrPropertyName);

                case TryStatementSyntax tryStatement:
                    return IsAssignedIn(model, typeDeclaration, visitedMethods, tryStatement.Block, fieldOrPropertyName)
                        || (tryStatement.Finally != null
                            && IsAssignedIn(model, typeDeclaration, visitedMethods, tryStatement.Finally.Block, fieldOrPropertyName));

                case UsingStatementSyntax usingStatement:
                    return IsAssignedIn(model, typeDeclaration, visitedMethods, usingStatement.Statement, fieldOrPropertyName);

                default:
                    return false;
            }
        }

        private static bool IsAssignedIn(
            SemanticModel model,
            TypeDeclarationSyntax typeDeclaration,
            HashSet<SyntaxNode> visitedMethods,
            SyntaxList<StatementSyntax> statements,
            string fieldOrPropertyName)
        {
            foreach (StatementSyntax statement in statements)
            {
                if (IsAssignedIn(model, typeDeclaration, visitedMethods, statement, fieldOrPropertyName))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAssignedIn(
            SemanticModel model,
            TypeDeclarationSyntax typeDeclaration,
            HashSet<SyntaxNode> visitedMethods,
            InvocationExpressionSyntax invocationExpression,
            string fieldOrPropertyName)
        {
            IMethodSymbol? calledMethod = model.GetSymbolInfo(invocationExpression).Symbol as IMethodSymbol;

            SyntaxNode? syntaxNode = calledMethod?.DeclaringSyntaxReferences.FirstOrDefault()?
                .GetSyntax();

            if (syntaxNode is MethodDeclarationSyntax method)
            {
                if (method.Parent == typeDeclaration)
                {
                    if (visitedMethods.Add(method))
                    {
                        return IsAssignedIn(model, typeDeclaration, visitedMethods, method.ExpressionBody, method.Body, fieldOrPropertyName);
                    }
                }
            }
            else if (syntaxNode is LocalFunctionStatementSyntax localFunction)
            {
                if (visitedMethods.Add(localFunction))
                {
                    return IsAssignedIn(model, typeDeclaration, visitedMethods, localFunction.ExpressionBody, localFunction.Body, fieldOrPropertyName);
                }
            }

            return false;
        }

        private static bool IsAssignedIn(
            SemanticModel model,
            TypeDeclarationSyntax typeDeclaration,
            HashSet<SyntaxNode> visitedMethods,
            ExpressionSyntax? expressionStatement,
            string fieldOrPropertyName)
        {
            if (expressionStatement is AwaitExpressionSyntax awaitExpression)
            {
                expressionStatement = awaitExpression.Expression;
                if (expressionStatement is InvocationExpressionSyntax awaitInvocationExpression
                    && awaitInvocationExpression.Expression is MemberAccessExpressionSyntax awaitMemberAccessExpression
                    && string.Equals(awaitMemberAccessExpression.Name.Identifier.Text, "ConfigureAwait", StringComparison.Ordinal))
                {
                    expressionStatement = awaitMemberAccessExpression.Expression;
                }
            }

            if (expressionStatement is AssignmentExpressionSyntax assignmentExpression)
            {
                if (assignmentExpression.Left is TupleExpressionSyntax tupleExpression)
                {
                    foreach (ArgumentSyntax argument in tupleExpression.Arguments)
                    {
                        if (string.Equals(GetIdentifier(argument.Expression), fieldOrPropertyName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
                else
                {
                    if (string.Equals(GetIdentifier(assignmentExpression.Left), fieldOrPropertyName, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
            else if (expressionStatement is InvocationExpressionSyntax invocationExpression)
            {
                if (invocationExpression.Expression is MemberAccessExpressionSyntax memberAccessExpression
                    && memberAccessExpression.Expression is InvocationExpressionSyntax awaitedInvocationExpression
                    && string.Equals(memberAccessExpression.Name.Identifier.Text, "Wait", StringComparison.Ordinal))
                {
                    invocationExpression = awaitedInvocationExpression;
                }

                string? identifier = GetIdentifier(invocationExpression.Expression);

                if (!string.IsNullOrEmpty(identifier)
                    && IsAssignedIn(model, typeDeclaration, visitedMethods, invocationExpression, fieldOrPropertyName))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? GetIdentifier(ExpressionSyntax expression)
        {
            if (expression is IdentifierNameSyntax identifierName)
            {
                return identifierName.Identifier.Text;
            }
            else if (expression is MemberAccessExpressionSyntax memberAccessExpression
                && memberAccessExpression.Expression is ThisExpressionSyntax)
            {
                return memberAccessExpression.Name.Identifier.Text;
            }

            return null;
        }
    }
}
