// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/TestCaseSourceUsage/TestCaseSourceUsesStringAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0102, AA0111 to AA0120: report invalid uses of the TestCaseSourceAttribute (string target instead of nameof,
    /// missing source, source not IEnumerable, no default constructor, non-static source, parameter count mismatch,
    /// source does not return IEnumerable, parameters supplied to a field or property).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestCaseSourceUsesStringAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0102 and AA0111 to AA0120.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            NUnitDiagnostics.TestCaseSourceStringUsage,
            NUnitDiagnostics.TestCaseSourceIsMissing,
            NUnitDiagnostics.TestCaseSourceSourceTypeNotIEnumerable,
            NUnitDiagnostics.TestCaseSourceSourceTypeNoDefaultConstructor,
            NUnitDiagnostics.TestCaseSourceSourceIsNotStatic,
            NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
            NUnitDiagnostics.TestCaseSourceDoesNotReturnIEnumerable,
            NUnitDiagnostics.TestCaseSourceSuppliesParametersToFieldOrProperty);

        /// <summary>
        /// Registers the syntax-node action that analyzes TestCaseSourceAttribute usage.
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
            INamedTypeSymbol? testCaseSourceAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseSourceAttribute);
            if (testCaseSourceAttribute == null)
            {
                return;
            }

            INamedTypeSymbol? cancelAfterType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
            INamedTypeSymbol? cancellationTokenType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

            context.RegisterSyntaxNodeAction(syntaxContext => AnalyzeAttribute(syntaxContext, testCaseSourceAttribute, cancelAfterType, cancellationTokenType), SyntaxKind.Attribute);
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
            AttributeArgumentListSyntax? argumentList = attributeNode.ArgumentList;

            if (stringConstant == null && argumentList != null && argumentList.Arguments.Count == 1)
            {
                ReportSourceTypeArgument(context, attributeInfo, argumentList);
                return;
            }

            SyntaxNode? syntaxNode = attributeInfo.SyntaxNode;
            if (syntaxNode == null || stringConstant == null)
            {
                return;
            }

            ProcessSourceSymbol(context, syntaxNode, attributeInfo, stringConstant, cancelAfterType, cancellationTokenType);
        }

        private static void ReportSourceTypeArgument(SyntaxNodeAnalysisContext context, SourceAttributeInformation attributeInfo, AttributeArgumentListSyntax argumentList)
        {
            INamedTypeSymbol sourceType = attributeInfo.SourceType;
            bool typeImplementsIEnumerable = sourceType.IsIEnumerableOrIAsyncEnumerable(out _);
            bool typeHasDefaultConstructor = sourceType.Constructors.Any(c => c.Parameters.IsEmpty);
            if (!typeImplementsIEnumerable)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceSourceTypeNotIEnumerable,
                    argumentList.Arguments[0].GetLocation(),
                    sourceType.Name));
            }
            else if (!typeHasDefaultConstructor)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceSourceTypeNoDefaultConstructor,
                    argumentList.Arguments[0].GetLocation(),
                    sourceType.Name));
            }
        }

        private static void ProcessSourceSymbol(SyntaxNodeAnalysisContext context, SyntaxNode syntaxNode, SourceAttributeInformation attributeInfo, string stringConstant, INamedTypeSymbol? cancelAfterType, INamedTypeSymbol? cancellationTokenType)
        {
            ISymbol? symbol = SourceHelpers.GetMember(attributeInfo);
            if (symbol == null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceIsMissing,
                    syntaxNode.GetLocation(),
                    stringConstant));
                return;
            }

            SourceHelpers.ReportToUseNameOfIfApplicable(context, syntaxNode, attributeInfo, symbol, stringConstant, NUnitDiagnostics.TestCaseSourceStringUsage);

            if (!symbol.IsStatic)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceSourceIsNotStatic,
                    syntaxNode.GetLocation(),
                    stringConstant));
            }

            int? numberOfMethodParameters = attributeInfo.NumberOfMethodParameters;

            ITypeSymbol? elementType = null;
            switch (symbol)
            {
                case IPropertySymbol property:
                    elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, property.Type);
                    ReportIfParametersSupplied(context, syntaxNode, numberOfMethodParameters, "properties");
                    break;
                case IFieldSymbol field:
                    elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, field.Type);
                    ReportIfParametersSupplied(context, syntaxNode, numberOfMethodParameters, "fields");
                    break;
                case IMethodSymbol method:
                    elementType = ProcessMethodSymbol(context, syntaxNode, method, numberOfMethodParameters);
                    break;
            }

            if (elementType != null)
            {
                ProcessTestMethodForElementType(context, syntaxNode, elementType, cancelAfterType, cancellationTokenType);
            }
        }

        private static ITypeSymbol? ProcessMethodSymbol(SyntaxNodeAnalysisContext context, SyntaxNode syntaxNode, IMethodSymbol method, int? numberOfMethodParameters)
        {
            ITypeSymbol returnType = method.ReturnType;
            if (method.ReturnType.IsAwaitable(out ITypeSymbol? awaitedReturnType))
            {
                returnType = awaitedReturnType!;
            }

            ITypeSymbol? elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, returnType);

            int methodParametersFromAttribute = 0;
            if (numberOfMethodParameters.HasValue)
            {
                methodParametersFromAttribute = numberOfMethodParameters.Value;
            }
            if (method.Parameters.Length != methodParametersFromAttribute)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
                    syntaxNode.GetLocation(),
                    methodParametersFromAttribute,
                    method.Parameters.Length));
            }

            return elementType;
        }

        private static void ProcessTestMethodForElementType(SyntaxNodeAnalysisContext context, SyntaxNode syntaxNode, ITypeSymbol elementType, INamedTypeSymbol? cancelAfterType, INamedTypeSymbol? cancellationTokenType)
        {
            MethodDeclarationSyntax? testMethodDeclaration = syntaxNode.FirstAncestorOrSelf<MethodDeclarationSyntax>();
            if (testMethodDeclaration == null)
            {
                return;
            }

            IMethodSymbol? testMethod = context.SemanticModel.GetDeclaredSymbol(testMethodDeclaration, context.CancellationToken);
            if (testMethod == null)
            {
                return;
            }

            bool hasCancelAfterAttribute = testMethod.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType)) ||
                testMethod.ContainingType.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType));

            (uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters) = testMethod.GetParameterCounts(hasCancelAfterAttribute, cancellationTokenType);

            if (IsElementTypeNeedingParameters(elementType, context.SemanticModel.Compilation))
            {
                if (HasTooFewParameters(methodRequiredParameters, methodOptionalParameters, methodParamsParameters, testMethod.IsGenericMethod))
                {
                    ReportParameterMismatch(context, syntaxNode, ">0", methodRequiredParameters + methodOptionalParameters);
                }
            }
            else if (HasTooManyOrNoParameters(methodRequiredParameters, methodOptionalParameters, methodParamsParameters))
            {
                ReportParameterMismatch(context, syntaxNode, 1, methodRequiredParameters);
            }
        }

        private static bool IsElementTypeNeedingParameters(ITypeSymbol elementType, Compilation compilation)
        {
            return elementType.SpecialType != SpecialType.System_String
                && (elementType.SpecialType == SpecialType.System_Object
                    || elementType.IsIEnumerable(out _)
                    || IsOrDerivesFrom(elementType, compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseParameters)));
        }

        private static bool HasTooFewParameters(uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters, bool isGenericMethod)
        {
            return methodRequiredParameters + methodOptionalParameters + methodParamsParameters < 1 && !isGenericMethod;
        }

        private static bool HasTooManyOrNoParameters(uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters)
        {
            return methodRequiredParameters > 1
                || methodRequiredParameters + methodOptionalParameters + methodParamsParameters == 0;
        }

        private static void ReportParameterMismatch(SyntaxNodeAnalysisContext context, SyntaxNode syntaxNode, object expected, uint actual)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
                syntaxNode.GetLocation(),
                expected,
                actual));
        }

        private static ITypeSymbol? ReportIfSymbolNotIEnumerable(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            ITypeSymbol typeSymbol)
        {
            if (!typeSymbol.IsIEnumerableOrIAsyncEnumerable(out ITypeSymbol? elementType))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceDoesNotReturnIEnumerable,
                    syntaxNode.GetLocation(),
                    typeSymbol));
                return null;
            }
            else
            {
                return elementType == null ? context.Compilation.GetSpecialType(SpecialType.System_Object) : elementType;
            }
        }

        private static void ReportIfParametersSupplied(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            int? numberOfMethodParameters,
            string kind)
        {
            if (numberOfMethodParameters > 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceSuppliesParametersToFieldOrProperty,
                    syntaxNode.GetLocation(),
                    numberOfMethodParameters,
                    kind));
            }
        }

        private static bool IsOrDerivesFrom(ITypeSymbol type, ITypeSymbol? baseType)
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
