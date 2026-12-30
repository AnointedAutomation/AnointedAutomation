// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/SourceCommon/SourceHelpers.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit.SourceCommon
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

                string nameOfTarget = SymbolEqualityComparer.Default.Equals(attributeInfo.SourceType, context.ContainingSymbol?.ContainingType)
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
            ISymbol? attributeSymbol = context.SemanticModel.GetSymbolInfo(attributeNode).Symbol;

            if (valueSourceType.ContainingAssembly.Identity == attributeSymbol?.ContainingAssembly.Identity &&
                typeName is attributeSymbol?.ContainingType.Name)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                return ExtractInfoFromAttribute(context, attributeNode);
            }

            return null;
        }

        public static ISymbol? GetMember(SourceAttributeInformation attributeInformation)
        {
            if (attributeInformation.SourceName is null || !SyntaxFacts.IsValidIdentifier(attributeInformation.SourceName))
            {
                return null;
            }

            return attributeInformation.SourceType.GetMember(attributeInformation.SourceName);
        }

        public static ISymbol? GetMember(this INamedTypeSymbol typeSymbol, string name)
        {
            ISymbol? symbol = typeSymbol
                .GetMembers(name)
                .FirstOrDefault(m => m.Kind is SymbolKind.Field
                    or SymbolKind.Property
                    or SymbolKind.Method);

            if (symbol is null && typeSymbol.BaseType is not null)
            {
                ISymbol? baseSymbol = GetMember(typeSymbol.BaseType, name);

                if (baseSymbol?.DeclaredAccessibility != Accessibility.Private)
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

            ExpressionSyntax? firstArgumentExpression = positionalArguments[0]?.Expression;
            if (firstArgumentExpression is null)
            {
                return null;
            }

            if (firstArgumentExpression is TypeOfExpressionSyntax typeofSyntax)
            {
                INamedTypeSymbol? sourceType = context.SemanticModel.GetSymbolInfo(typeofSyntax.Type).Symbol as INamedTypeSymbol;
                return ExtractElementsInAttribute(context, sourceType, positionalArguments, 1);
            }
            else
            {
                INamedTypeSymbol? sourceType = context.ContainingSymbol?.ContainingType;
                return ExtractElementsInAttribute(context, sourceType, positionalArguments, 0);
            }
        }

        private static SourceAttributeInformation? ExtractElementsInAttribute(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol? sourceType,
            ImmutableArray<AttributeArgumentSyntax> positionalArguments,
            int sourceNameIndex)
        {
            if (sourceType is null)
            {
                return null;
            }

            SyntaxNode? syntaxNode = null;
            string? sourceName = null;
            bool isStringLiteral = false;
            if (positionalArguments.Length > sourceNameIndex)
            {
                (SyntaxNode? syntaxNodeResult, string? sourceNameResult, bool isStringLiteralResult)? syntaxNameAndType = GetSyntaxStringConstantAndType(context, positionalArguments, sourceNameIndex);

                if (syntaxNameAndType is null)
                {
                    return null;
                }

                (syntaxNode, sourceName, isStringLiteral) = syntaxNameAndType.Value;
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

            AttributeArgumentSyntax? argumentSyntax = arguments[index];

            if (argumentSyntax is null)
            {
                return null;
            }

            Optional<object?> possibleConstant = context.SemanticModel.GetConstantValue(argumentSyntax.Expression);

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
            ArrayCreationExpressionSyntax? lastExpression = attributeArgumentSyntax?.Expression as ArrayCreationExpressionSyntax;
            return lastExpression?.Initializer?.Expressions.Count;
        }
    }
}
