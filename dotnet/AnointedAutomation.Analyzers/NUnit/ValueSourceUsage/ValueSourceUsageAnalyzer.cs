// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ValueSourceUsage/ValueSourceUsageAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.ValueSourceUsage
{
    /// <summary>
    /// AA0121 to AA0125: report invalid uses of the ValueSourceAttribute.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ValueSourceUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor missingSourceDescriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValueSourceIsMissing,
            title: ValueSourceUsageConstants.SourceDoesNotSpecifyAnExistingMemberTitle,
            messageFormat: ValueSourceUsageConstants.SourceDoesNotSpecifyAnExistingMemberMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: ValueSourceUsageConstants.SourceDoesNotSpecifyAnExistingMemberDescription);

        private static readonly DiagnosticDescriptor considerNameOfDescriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValueSourceStringUsage,
            title: ValueSourceUsageConstants.ConsiderNameOfInsteadOfStringConstantAnalyzerTitle,
            messageFormat: SourceCommonConstants.ConsiderNameOfInsteadOfStringConstantMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Warning,
            description: ValueSourceUsageConstants.ConsiderNameOfInsteadOfStringConstantDescription);

        private static readonly DiagnosticDescriptor sourceNotStaticDescriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValueSourceIsNotStatic,
            title: SourceCommonConstants.SourceIsNotStaticTitle,
            messageFormat: SourceCommonConstants.SourceIsNotStaticMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: SourceCommonConstants.SourceIsNotStaticDescription);

        private static readonly DiagnosticDescriptor methodExpectParameters = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValueSourceMethodExpectParameters,
            title: ValueSourceUsageConstants.MethodExpectParametersTitle,
            messageFormat: ValueSourceUsageConstants.MethodExpectParametersMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: ValueSourceUsageConstants.MethodExpectParametersDescription);

        private static readonly DiagnosticDescriptor sourceDoesNotReturnIEnumerable = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValueSourceDoesNotReturnIEnumerable,
            title: ValueSourceUsageConstants.SourceDoesNotReturnIEnumerableTitle,
            messageFormat: ValueSourceUsageConstants.SourceDoesNotReturnIEnumerableMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: ValueSourceUsageConstants.SourceDoesNotReturnIEnumerableDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0121 to AA0125.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            considerNameOfDescriptor,
            missingSourceDescriptor,
            sourceNotStaticDescriptor,
            methodExpectParameters,
            sourceDoesNotReturnIEnumerable);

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
            INamedTypeSymbol? typeValueSourceAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeValueSourceAttribute);
            if (typeValueSourceAttribute == null)
            {
                return;
            }

            context.RegisterSyntaxNodeAction(syntaxContext => AnalyzeAttribute(syntaxContext, typeValueSourceAttribute), SyntaxKind.Attribute);
        }

        private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, INamedTypeSymbol valueSourceType)
        {
            SourceAttributeInformation? attributeInfo = SourceHelpers.GetSourceAttributeInformation(
                context,
                valueSourceType,
                NUnitFrameworkConstants.NameOfValueSourceAttribute);

            if (attributeInfo == null)
            {
                return;
            }

            string? stringConstant = attributeInfo.SourceName;
            SyntaxNode? syntaxNode = attributeInfo.SyntaxNode;

            if (syntaxNode == null || stringConstant == null)
            {
                return;
            }

            ISymbol? symbol = SourceHelpers.GetMember(attributeInfo);
            if (symbol == null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    missingSourceDescriptor,
                    syntaxNode.GetLocation(),
                    stringConstant));
            }
            else
            {
                SourceHelpers.ReportToUseNameOfIfApplicable(
                    context,
                    syntaxNode,
                    attributeInfo,
                    symbol,
                    stringConstant,
                    considerNameOfDescriptor);

                if (!symbol.IsStatic)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        sourceNotStaticDescriptor,
                        syntaxNode.GetLocation(),
                        stringConstant));
                }

                ReportIfSymbolNotIEnumerable(context, symbol, syntaxNode);

                if (symbol is IMethodSymbol methodSymbol && methodSymbol.Parameters.Length != 0)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        methodExpectParameters,
                        syntaxNode.GetLocation(),
                        methodSymbol.Parameters.Length));
                }
            }
        }

        private static void ReportIfSymbolNotIEnumerable(
            SyntaxNodeAnalysisContext context,
            ISymbol symbol,
            SyntaxNode syntaxNode)
        {
            ITypeSymbol? memberType = symbol switch
            {
                IPropertySymbol property => property.Type,
                IFieldSymbol field => field.Type,
                IMethodSymbol method => method.ReturnType,
                _ => null
            };

            if (memberType != null)
            {
                if (symbol is IMethodSymbol && memberType.IsAwaitable(out ITypeSymbol? returnType) && returnType != null)
                    memberType = returnType;

                if (!memberType.IsIEnumerableOrIAsyncEnumerable(out ITypeSymbol? _))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        sourceDoesNotReturnIEnumerable,
                        syntaxNode.GetLocation(),
                        memberType));
                }
            }
        }
    }
}
