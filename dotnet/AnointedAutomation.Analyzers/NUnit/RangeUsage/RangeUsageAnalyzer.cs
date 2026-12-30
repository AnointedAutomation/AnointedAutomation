// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/RangeUsage/RangeUsageAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.RangeUsage
{
    /// <summary>
    /// AA0135 to AA0138: report invalid RangeAttribute usage and parameter type mismatches.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class RangeUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor stepIsZero = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.RangeUsesZeroStep,
            title: RangeUsageConstants.StepMustNotBeZeroTitle,
            messageFormat: RangeUsageConstants.StepMustNotBeZeroMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: RangeUsageConstants.StepMustNotBeZeroDescription);

        private static readonly DiagnosticDescriptor invalidIncrementingRange = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.RangeInvalidIncrementing,
            title: RangeUsageConstants.InvalidIncrementingRangeTitle,
            messageFormat: RangeUsageConstants.InvalidIncrementingRangeMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: RangeUsageConstants.InvalidIncrementingRangeDescription);

        private static readonly DiagnosticDescriptor invalidDecremantingRange = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.RangeInvalidDecrementing,
            title: RangeUsageConstants.InvalidDecrementingRangeTitle,
            messageFormat: RangeUsageConstants.InvalidDecrementingRangeMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: RangeUsageConstants.InvalidDecrementingRangeDescription);

        private static readonly DiagnosticDescriptor mismatchParameterType = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.AttributeValueMismatchedParameterType,
            title: RangeUsageConstants.MismatchParameterTypeTitle,
            messageFormat: RangeUsageConstants.MismatchParameterTypeMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: RangeUsageConstants.MismatchParameterTypeDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0135 to AA0138.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            stepIsZero,
            invalidIncrementingRange,
            invalidDecremantingRange,
            mismatchParameterType);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(AnalyzeCompilationStart);
        }

        private static void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            INamedTypeSymbol? typeRangeAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeRangeAttribute);
            if (typeRangeAttribute == null)
            {
                return;
            }

            context.RegisterSyntaxNodeAction(syntaxContext => AnalyzeAttribute(syntaxContext, typeRangeAttribute), SyntaxKind.Attribute);
        }

        private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, INamedTypeSymbol rangeAttributeType)
        {
            if (!TryGetRangeAttribute(context, rangeAttributeType, out AttributeSyntax? attributeNode, out IParameterSymbol? parameter, out AttributeData? attribute))
            {
                return;
            }

            if (attributeNode == null || parameter == null || attribute == null)
            {
                return;
            }

            TypedConstant from = attribute.ConstructorArguments[0];
            TypedConstant to = attribute.ConstructorArguments[1];
            ReportMismatchedParameterType(context, attributeNode, parameter, from);

            object? fromValue = from.Value;
            object? toValue = to.Value;
            if (!TryGetStep(attribute, fromValue, toValue, out double stepAsDouble))
            {
                return;
            }

            if (stepAsDouble == 0.0)
            {
                // Report diagnostic for zero step
                context.ReportDiagnostic(Diagnostic.Create(
                    stepIsZero,
                    attributeNode.GetLocation()));
                return;
            }

            ReportInvalidRangeDirection(context, attributeNode, stepAsDouble, fromValue, toValue);
        }

        private static bool TryGetStep(
            AttributeData attribute,
            object? fromValue,
            object? toValue,
            out double stepAsDouble)
        {
            object? stepValue = null;
            if (attribute.ConstructorArguments.Length > 2)
            {
                stepValue = attribute.ConstructorArguments[2].Value;
            }

            if (stepValue == null)
            {
                // In most cases, no step will automatically determine direction,
                // except when 'from' and 'to' are unsigned.
                // In that case 'step' is always '1'.
                if (!AreBothUnsigned(fromValue, toValue))
                {
                    stepAsDouble = 0.0;
                    return false;
                }

                stepValue = 1U;
            }

            stepAsDouble = ToDouble(stepValue);
            return true;
        }

        private static void ReportInvalidRangeDirection(
            SyntaxNodeAnalysisContext context,
            AttributeSyntax attributeNode,
            double stepAsDouble,
            object? fromValue,
            object? toValue)
        {
            double fromAsDouble = ToDouble(fromValue);
            double toAsDouble = ToDouble(toValue);

            if (stepAsDouble < 0.0 && fromAsDouble < toAsDouble)
            {
                // Report diagnostic for invalid decrementing range
                context.ReportDiagnostic(Diagnostic.Create(
                    invalidDecremantingRange,
                    attributeNode.GetLocation()));
            }
            else if (stepAsDouble > 0.0 && fromAsDouble > toAsDouble)
            {
                // Report diagnostic for invalid incrementing range
                context.ReportDiagnostic(Diagnostic.Create(
                    invalidIncrementingRange,
                    attributeNode.GetLocation()));
            }
        }

        private static bool TryGetRangeAttribute(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol rangeAttributeType,
            out AttributeSyntax? attributeNode,
            out IParameterSymbol? parameter,
            out AttributeData? attribute)
        {
            attributeNode = null;
            parameter = null;
            attribute = null;

            if (context.Node is not AttributeSyntax node || !HasExpectedArgumentCount(node))
            {
                return false;
            }

            if (node.Parent == null || node.Parent.Parent is not ParameterSyntax parameterNode)
            {
                return false;
            }

            if (!IsRangeAttribute(context, node, rangeAttributeType))
            {
                return false;
            }

            // Use the semantic model to get the attribute arguments.
            // The Syntax path would require use to evaluate constant expressions as it returns tokens not values.
            parameter = context.SemanticModel.GetDeclaredSymbol(parameterNode, context.CancellationToken);
            if (parameter == null)
            {
                return false;
            }

            attribute = FindRangeAttribute(parameter, rangeAttributeType);
            if (attribute == null)
            {
                parameter = null;
                return false;
            }

            attributeNode = node;
            return true;
        }

        private static bool HasExpectedArgumentCount(AttributeSyntax node)
        {
            if (node.ArgumentList == null)
            {
                return false;
            }

            int argumentCount = node.ArgumentList.Arguments.Count;
            return argumentCount >= 2 && argumentCount <= 3;
        }

        private static bool IsRangeAttribute(
            SyntaxNodeAnalysisContext context,
            AttributeSyntax node,
            INamedTypeSymbol rangeAttributeType)
        {
            return node.Name.ToString().Contains("Range", StringComparison.Ordinal)
                && SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetTypeInfo(node, context.CancellationToken).Type,
                    rangeAttributeType);
        }

        private static AttributeData? FindRangeAttribute(IParameterSymbol parameter, INamedTypeSymbol rangeAttributeType)
        {
            return parameter
                .GetAttributes()
                .FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, rangeAttributeType));
        }

        private static void ReportMismatchedParameterType(
            SyntaxNodeAnalysisContext context,
            AttributeSyntax attributeNode,
            IParameterSymbol parameter,
            TypedConstant from)
        {
            ITypeSymbol? fromType = from.Type;
            if (parameter.Type != null && fromType != null &&
                !SymbolEqualityComparer.Default.Equals(parameter.Type, fromType) &&
                !NUnitParamAttributeTypeConversions.CanConvert(fromType, parameter.Type))
            {
                // Report diagnostic for mismatched parameter type
                context.ReportDiagnostic(Diagnostic.Create(
                    mismatchParameterType,
                    attributeNode.GetLocation(),
                    fromType,
                    parameter.Type));
            }
        }

        private static bool AreBothUnsigned(object? fromValue, object? toValue)
        {
            bool fromIsUnsigned = fromValue is uint || fromValue is ulong;
            bool toIsUnsigned = toValue is uint || toValue is ulong;
            return fromIsUnsigned && toIsUnsigned;
        }

        private static double ToDouble(object? value)
        {
            if (value is double doubleValue)
            {
                return doubleValue;
            }

            return Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }
    }
}
