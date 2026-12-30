// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/TestMethodUsage/TestMethodUsageAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style. The NUnit1027 rule is out of scope for this port and is not included.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0105 to AA0107 and AA0112 to AA0114: report invalid use of ExpectedResult and invalid async test method
    /// return types.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestMethodUsageAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0105 to AA0107 and AA0112 to AA0114.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(NUnitDiagnostics.TestMethodExpectedResultTypeMismatch,
                NUnitDiagnostics.TestMethodSpecifiedExpectedResultForVoid,
                NUnitDiagnostics.TestMethodNoExpectedResultButNonVoidReturnType,
                NUnitDiagnostics.TestMethodAsyncNoExpectedResultAndVoidReturnType,
                NUnitDiagnostics.TestMethodAsyncNoExpectedResultAndNonTaskReturnType,
                NUnitDiagnostics.TestMethodAsyncExpectedResultAndNonGenericTaskReturnType);

        /// <summary>
        /// Registers a symbol action to analyze ExpectedResult and async return type usage on methods.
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
            INamedTypeSymbol? testCaseType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseAttribute);
            INamedTypeSymbol? testType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestAttribute);

            if (testCaseType == null || testType == null)
            {
                return;
            }

            context.RegisterSymbolAction(symbolContext => AnalyzeMethod(symbolContext, testCaseType, testType), SymbolKind.Method);
        }

        private static void AnalyzeMethod(
            SymbolAnalysisContext context,
            INamedTypeSymbol testCaseType,
            INamedTypeSymbol testType)
        {
            IMethodSymbol methodSymbol = (IMethodSymbol)context.Symbol;

            ImmutableArray<AttributeData> methodAttributes = methodSymbol.GetAttributes();

            foreach (AttributeData testCaseAttribute in methodAttributes.Where(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, testCaseType)))
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                AnalyzeExpectedResult(context, testCaseAttribute, methodSymbol);
            }

            bool hasITestBuilderAttribute = HasITestBuilderAttribute(context.Compilation, methodAttributes);

            if (!hasITestBuilderAttribute)
            {
                AttributeData? testAttribute = methodAttributes.SingleOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, testType));
                if (testAttribute != null)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();
                    AnalyzeExpectedResult(context, testAttribute, methodSymbol);
                }
            }
        }

        private static bool HasITestBuilderAttribute(Compilation compilation, ImmutableArray<AttributeData> attributes)
        {
            return attributes.Any(a => a.DerivesFromITestBuilder(compilation));
        }

        private static void AnalyzeExpectedResult(SymbolAnalysisContext context,
            AttributeData attribute, IMethodSymbol methodSymbol)
        {
            if (attribute.NamedArguments.TryGetValue(NUnitFrameworkConstants.NameOfExpectedResult,
                out TypedConstant expectedResultNamedArgument))
            {
                ExpectedResultSupplied(context, methodSymbol, attribute, expectedResultNamedArgument);
            }
            else
            {
                NoExpectedResultSupplied(context, methodSymbol, attribute);
            }
        }

        private static void ExpectedResultSupplied(
            SymbolAnalysisContext context,
            IMethodSymbol methodSymbol,
            AttributeData attributeData,
            TypedConstant expectedResultNamedArgument)
        {
            ITypeSymbol methodReturnValueType = methodSymbol.ReturnType;

            if (methodReturnValueType.IsAwaitable(out ITypeSymbol? awaitReturnType))
            {
                if (awaitReturnType!.SpecialType == SpecialType.System_Void)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestMethodAsyncExpectedResultAndNonGenericTaskReturnType,
                        attributeData.ApplicationSyntaxReference.GetLocation(),
                        methodReturnValueType.ToDisplayString()));
                }
                else
                {
                    ReportIfExpectedResultTypeCannotBeAssignedToReturnType(
                        ref context, attributeData, expectedResultNamedArgument, awaitReturnType);
                }
            }
            else
            {
                if (methodReturnValueType.SpecialType == SpecialType.System_Void)
                {
                    Location? expectedResultLocation = GetExpectedArgumentLocation(attributeData);

                    if (expectedResultLocation != null)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(
                            NUnitDiagnostics.TestMethodSpecifiedExpectedResultForVoid,
                            expectedResultLocation));
                    }
                }
                else
                {
                    ReportIfExpectedResultTypeCannotBeAssignedToReturnType(
                        ref context, attributeData, expectedResultNamedArgument, methodReturnValueType);
                }
            }
        }

        private static void ReportIfExpectedResultTypeCannotBeAssignedToReturnType(
            ref SymbolAnalysisContext context,
            AttributeData attributeData,
            TypedConstant expectedResultNamedArgument,
            ITypeSymbol typeSymbol)
        {
            if (typeSymbol.IsTypeParameterAndDeclaredOnMethod())
            {
                return;
            }

            if (!expectedResultNamedArgument.CanAssignTo(typeSymbol, context.Compilation))
            {
                Location? location = GetExpectedArgumentLocation(attributeData);

                if (location != null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestMethodExpectedResultTypeMismatch,
                        location,
                        typeSymbol.MetadataName));
                }
            }
        }

        private static void NoExpectedResultSupplied(
            SymbolAnalysisContext context,
            IMethodSymbol methodSymbol,
            AttributeData attributeData)
        {
            ITypeSymbol methodReturnValueType = methodSymbol.ReturnType;

            if (methodSymbol.IsAsync
                && methodReturnValueType.SpecialType == SpecialType.System_Void)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestMethodAsyncNoExpectedResultAndVoidReturnType,
                    attributeData.ApplicationSyntaxReference.GetLocation()));
            }
            else if (methodReturnValueType.IsAwaitable(out ITypeSymbol? awaitReturnType))
            {
                if (awaitReturnType!.SpecialType != SpecialType.System_Void)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestMethodAsyncNoExpectedResultAndNonTaskReturnType,
                        attributeData.ApplicationSyntaxReference.GetLocation(),
                        methodReturnValueType.ToDisplayString()));
                }
            }
            else
            {
                if (methodReturnValueType.SpecialType != SpecialType.System_Void)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestMethodNoExpectedResultButNonVoidReturnType,
                        attributeData.ApplicationSyntaxReference.GetLocation(),
                        methodReturnValueType.ToDisplayString()));
                }
            }
        }

        private static Location? GetExpectedArgumentLocation(AttributeData attributeData)
        {
            AttributeArgumentSyntax? expectedResultArgument = attributeData.GetNamedArgumentSyntax(NUnitFrameworkConstants.NameOfExpectedResult);
            return expectedResultArgument == null ? null : expectedResultArgument.GetLocation();
        }
    }
}
