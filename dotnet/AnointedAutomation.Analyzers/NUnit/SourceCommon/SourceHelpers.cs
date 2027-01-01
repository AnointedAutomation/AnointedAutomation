// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/SourceCommon/SourceHelpers.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class SourceHelpers
    {
        public static void ReportToUseNameOfIfApplicable(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            SourceAttributeInformation attributeInfo,
            ISymbol symbol,
            string stringConstant,
            DiagnosticDescriptor considerNameOfDescriptor)
        {
            bool sourceIsAccessible = context.SemanticModel.IsAccessible(
                syntaxNode.GetLocation().SourceSpan.Start,
                symbol);

            if (attributeInfo.IsStringLiteral && sourceIsAccessible)
            {
                string nameOfClassTarget = attributeInfo.SourceType.ToMinimalDisplayString(
                    context.SemanticModel,
                    syntaxNode.GetLocation().SourceSpan.Start);

                ISymbol? containingSymbol = context.ContainingSymbol;
                INamedTypeSymbol? containingType = containingSymbol == null ? null : containingSymbol.ContainingType;
                string nameOfTarget = SymbolEqualityComparer.Default.Equals(attributeInfo.SourceType, containingType)
                    ? stringConstant
                    : $"{nameOfClassTarget}.{stringConstant}";

                ImmutableDictionary<string, string?> properties = new Dictionary<string, string?>
                    {
                        { SourceCommonConstants.PropertyKeyNameOfTarget, nameOfTarget }
                    }.ToImmutableDictionary();

                context.ReportDiagnostic(Diagnostic.Create(
                    considerNameOfDescriptor,
                    syntaxNode.GetLocation(),
                    properties.ToImmutableDictionary(),
                    nameOfTarget,
                    stringConstant));
            }
        }

        public static SourceAttributeInformation? GetSourceAttributeInformation(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol valueSourceType,
            string typeName)
        {
            AttributeSyntax attributeNode = (AttributeSyntax)context.Node;
            ISymbol? attributeSymbol = context.SemanticModel.GetSymbolInfo(attributeNode, context.CancellationToken).Symbol;

            if (attributeSymbol == null)
            {
                return null;
            }

            IAssemblySymbol? attributeAssembly = attributeSymbol.ContainingAssembly;
            INamedTypeSymbol? attributeType = attributeSymbol.ContainingType;
            if (valueSourceType.ContainingAssembly.Identity == (attributeAssembly == null ? null : attributeAssembly.Identity) &&
                string.Equals(typeName, attributeType == null ? null : attributeType.Name, System.StringComparison.Ordinal))
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                return ExtractInfoFromAttribute(context, attributeNode);
            }

            return null;
        }

        public static ISymbol? GetMember(SourceAttributeInformation attributeInformation)
        {
            if (attributeInformation.SourceName == null || !SyntaxFacts.IsValidIdentifier(attributeInformation.SourceName))
            {
                return null;
            }

            return attributeInformation.SourceType.GetMember(attributeInformation.SourceName);
        }

        public static ISymbol? GetMember(this INamedTypeSymbol typeSymbol, string name)
        {
            ISymbol? symbol = typeSymbol
                .GetMembers(name)
                .FirstOrDefault(m => m.Kind == SymbolKind.Field
                    || m.Kind == SymbolKind.Property
                    || m.Kind == SymbolKind.Method);

            if (symbol == null && typeSymbol.BaseType != null)
            {
                ISymbol? baseSymbol = GetMember(typeSymbol.BaseType, name);

                if (baseSymbol != null && baseSymbol.DeclaredAccessibility != Accessibility.Private)
                {
                    symbol = baseSymbol;
                }
            }

            return symbol;
        }

        public static SourceAttributeInformation? ExtractInfoFromAttribute(
            SyntaxNodeAnalysisContext context,
            AttributeSyntax attributeSyntax)
        {
            (ImmutableArray<AttributeArgumentSyntax> positionalArguments, _) = attributeSyntax.GetArguments();

            if (positionalArguments.Length < 1)
            {
                return null;
            }

            AttributeArgumentSyntax firstArgument = positionalArguments[0];
            ExpressionSyntax? firstArgumentExpression = firstArgument == null ? null : firstArgument.Expression;
            if (firstArgumentExpression == null)
            {
                return null;
            }

            if (firstArgumentExpression is TypeOfExpressionSyntax typeofSyntax)
            {
                INamedTypeSymbol? sourceType = context.SemanticModel.GetSymbolInfo(typeofSyntax.Type, context.CancellationToken).Symbol as INamedTypeSymbol;
                return ExtractElementsInAttribute(context, sourceType, positionalArguments, 1);
            }

            ISymbol? containingSymbol = context.ContainingSymbol;
            INamedTypeSymbol? sourceType2 = containingSymbol == null ? null : containingSymbol.ContainingType;
            return ExtractElementsInAttribute(context, sourceType2, positionalArguments, 0);
        }

        private static SourceAttributeInformation? ExtractElementsInAttribute(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol? sourceType,
            ImmutableArray<AttributeArgumentSyntax> positionalArguments,
            int sourceNameIndex)
        {
            if (sourceType == null)
            {
                return null;
            }

            SyntaxNode? syntaxNode = null;
            string? sourceName = null;
            bool isStringLiteral = false;
            if (positionalArguments.Length > sourceNameIndex)
            {
                (SyntaxNode syntaxNode, string sourceName, bool isLiteral)? syntaxNameAndType = GetSyntaxStringConstantAndType(context, positionalArguments, sourceNameIndex);

                if (syntaxNameAndType == null)
                {
                    return null;
                }

                syntaxNode = syntaxNameAndType.Value.syntaxNode;
                sourceName = syntaxNameAndType.Value.sourceName;
                isStringLiteral = syntaxNameAndType.Value.isLiteral;
            }

            int? numMethodParams = null;
            if (positionalArguments.Length > sourceNameIndex + 1)
            {
                numMethodParams = GetNumberOfParametersToMethod(positionalArguments[sourceNameIndex + 1]);
            }

            return new SourceAttributeInformation(sourceType, sourceName, syntaxNode, isStringLiteral, numMethodParams);
        }

        private static (SyntaxNode syntaxNode, string sourceName, bool isLiteral)? GetSyntaxStringConstantAndType(
            SyntaxNodeAnalysisContext context,
            ImmutableArray<AttributeArgumentSyntax> arguments,
            int index)
        {
            if (index >= arguments.Length)
            {
                return null;
            }

            AttributeArgumentSyntax argumentSyntax = arguments[index];

            if (argumentSyntax == null)
            {
                return null;
            }

            Optional<object?> possibleConstant = context.SemanticModel.GetConstantValue(argumentSyntax.Expression, context.CancellationToken);

            if (possibleConstant.HasValue && possibleConstant.Value is string stringConstant)
            {
                SyntaxNode syntaxNode = argumentSyntax.Expression;
                bool isStringLiteral = syntaxNode is LiteralExpressionSyntax literal &&
                    literal.IsKind(SyntaxKind.StringLiteralExpression);

                return (syntaxNode, stringConstant, isStringLiteral);
            }

            return null;
        }

        private static int? GetNumberOfParametersToMethod(AttributeArgumentSyntax attributeArgumentSyntax)
        {
            ArrayCreationExpressionSyntax? lastExpression = attributeArgumentSyntax.Expression as ArrayCreationExpressionSyntax;
            if (lastExpression == null)
            {
                return null;
            }

            InitializerExpressionSyntax? initializer = lastExpression.Initializer;
            if (initializer == null)
            {
                return null;
            }

            return initializer.Expressions.Count;
        }

        public static bool IsOrDerivesFrom(ITypeSymbol type, ITypeSymbol? baseType)
        {
            if (baseType == null)
            {
                return false;
            }

            ITypeSymbol? typeAtHand = type;
            do
            {
                if (SymbolEqualityComparer.Default.Equals(typeAtHand, baseType))
                {
                    return true;
                }

                typeAtHand = typeAtHand.BaseType;
            }
            while (typeAtHand != null);

            return false;
        }
    }
}
