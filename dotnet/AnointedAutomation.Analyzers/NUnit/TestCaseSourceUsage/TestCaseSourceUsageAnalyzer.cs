// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestCaseSourceUsage/TestCaseSourceUsesStringAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.TestCaseSourceUsage
{
    /// <summary>
    /// AA0129 and AA0130: the TestCaseSource parameters must match the test method parameters in count and type.
    /// </summary>
    /// <summary>
    /// AA0129 and AA0130: the TestCaseSource parameters must match the test method parameters in count and type.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestCaseSourceUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor mismatchInNumberOfTestMethodParameters = DiagnosticDescriptorCreator.Create(
            id: DiagnosticIds.Rule129,
            title: TestCaseSourceUsageConstants.MismatchInNumberOfTestMethodParametersTitle,
            messageFormat: TestCaseSourceUsageConstants.MismatchInNumberOfTestMethodParametersMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: TestCaseSourceUsageConstants.MismatchInNumberOfTestMethodParametersDescription);

        private static readonly DiagnosticDescriptor mismatchWithTestMethodParameterType = DiagnosticDescriptorCreator.Create(
            id: DiagnosticIds.Rule130,
            title: TestCaseSourceUsageConstants.MismatchWithTestMethodParameterTypeTitle,
            messageFormat: TestCaseSourceUsageConstants.MismatchWithTestMethodParameterTypeMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: TestCaseSourceUsageConstants.MismatchWithTestMethodParameterTypeDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0129 and AA0130.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            mismatchInNumberOfTestMethodParameters,
            mismatchWithTestMethodParameterType);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterCompilationStartAction(startContext =>
            {
                INamedTypeSymbol? testCaseSourceAttribute = startContext.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseSourceAttribute);
                if (testCaseSourceAttribute == null)
                {
                    return;
                }

                INamedTypeSymbol? cancelAfterType = startContext.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
                INamedTypeSymbol? cancellationTokenType = startContext.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

                startContext.RegisterSyntaxNodeAction(
                    syntaxContext => AnalyzeAttribute(syntaxContext, testCaseSourceAttribute, cancelAfterType, cancellationTokenType),
                    SyntaxKind.Attribute);
            });
        }

        private static void AnalyzeAttribute(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol testCaseSourceAttribute,
            INamedTypeSymbol? cancelAfterType,
            INamedTypeSymbol? cancellationTokenType)
        {
            SourceAttributeInformation? attributeInfo = SourceHelpers.GetSourceAttributeInformation(
                context,
                testCaseSourceAttribute,
                NUnitFrameworkConstants.NameOfTestCaseSourceAttribute);

            if (attributeInfo == null)
            {
                return;
            }

            AttributeSyntax attributeNode = (AttributeSyntax)context.Node;
            string? stringConstant = attributeInfo.SourceName;

            if (stringConstant == null)
            {
                return;
            }

            SyntaxNode? syntaxNode = attributeInfo.SyntaxNode;
            if (syntaxNode == null)
            {
                return;
            }

            ISymbol? symbol = SourceHelpers.GetMember(attributeInfo);
            if (symbol == null)
            {
                return;
            }

            ITypeSymbol? elementType = GetSourceElementType(symbol);
            if (elementType == null)
            {
                return;
            }

            MethodDeclarationSyntax? testMethodDeclaration = attributeNode.FirstAncestorOrSelf<MethodDeclarationSyntax>();
            if (testMethodDeclaration == null)
            {
                return;
            }

            IMethodSymbol? testMethod = context.SemanticModel.GetDeclaredSymbol(testMethodDeclaration, context.CancellationToken);
            if (testMethod != null)
            {
                ReportTestMethodMismatch(
                    context,
                    syntaxNode,
                    testMethod,
                    elementType,
                    cancelAfterType,
                    cancellationTokenType);
            }
        }

        private static ITypeSymbol? GetSourceElementType(ISymbol symbol)
        {
            switch (symbol)
            {
                case IPropertySymbol property:
                    return GetElementType(property.Type);
                case IFieldSymbol field:
                    return GetElementType(field.Type);
                case IMethodSymbol method:
                    ITypeSymbol returnType = method.ReturnType;
                    if (!returnType.IsAwaitable(out ITypeSymbol? awaitedType))
                    {
                        awaitedType = returnType;
                    }

                    return awaitedType == null ? null : GetElementType(awaitedType);
                default:
                    return null;
            }
        }

        private static void ReportTestMethodMismatch(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            IMethodSymbol testMethod,
            ITypeSymbol elementType,
            INamedTypeSymbol? cancelAfterType,
            INamedTypeSymbol? cancellationTokenType)
        {
            bool hasCancelAfterAttribute = testMethod.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType))
                || testMethod.ContainingType.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType));

            (uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters) = testMethod.GetParameterCounts(hasCancelAfterAttribute, cancellationTokenType);

            if (IsObjectLikeElementType(elementType, context))
            {
                if (methodRequiredParameters + methodOptionalParameters + methodParamsParameters < 1 && !testMethod.IsGenericMethod)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        mismatchInNumberOfTestMethodParameters,
                        syntaxNode.GetLocation(),
                        ">0",
                        methodRequiredParameters + methodOptionalParameters));
                }

                return;
            }

            if (methodRequiredParameters == 1)
            {
                IParameterSymbol testMethodParameter = testMethod.Parameters.First();

                if (!NUnitEqualityComparerHelper.CanBeEqual(elementType, testMethodParameter.Type, context.Compilation))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        mismatchWithTestMethodParameterType,
                        syntaxNode.GetLocation(),
                        elementType,
                        testMethodParameter.Type,
                        testMethodParameter.Name));
                }
            }
            else if (methodRequiredParameters > 1
                || methodRequiredParameters + methodOptionalParameters + methodParamsParameters == 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    mismatchInNumberOfTestMethodParameters,
                    syntaxNode.GetLocation(),
                    1,
                    methodRequiredParameters));
            }
        }

        private static bool IsObjectLikeElementType(ITypeSymbol elementType, SyntaxNodeAnalysisContext context)
        {
            return elementType.SpecialType != SpecialType.System_String
                && (elementType.SpecialType == SpecialType.System_Object
                    || elementType.IsIEnumerable(out _)
                    || SourceHelpers.IsOrDerivesFrom(elementType, context.SemanticModel.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseParameters)));
        }

        private static ITypeSymbol? GetElementType(ITypeSymbol typeSymbol)
        {
            if (!typeSymbol.IsIEnumerableOrIAsyncEnumerable(out ITypeSymbol? elementType))
            {
                return null;
            }

            return elementType;
        }

    }
}
