// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/TestCaseUsage/TestCaseUsageAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0101, AA0103 and AA0104: report invalid uses of the TestCaseAttribute (parameter type mismatch, too few or
    /// too many arguments).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestCaseUsageAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0101, AA0103 and AA0104.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            NUnitDiagnostics.TestCaseNotEnoughArguments,
            NUnitDiagnostics.TestCaseParameterTypeMismatch,
            NUnitDiagnostics.TestCaseTooManyArguments);

        /// <summary>
        /// Registers a compilation-start action that registers a symbol action to analyze TestCaseAttribute usage on
        /// methods.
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
            if (testCaseType == null)
            {
                return;
            }

            INamedTypeSymbol? cancelAfterType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
            INamedTypeSymbol? cancellationTokenType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

            context.RegisterSymbolAction(symbolContext => AnalyzeMethod(symbolContext, testCaseType, cancelAfterType, cancellationTokenType), SymbolKind.Method);
        }

        private static void AnalyzeMethod(
            SymbolAnalysisContext context,
            INamedTypeSymbol testCaseType,
            INamedTypeSymbol? cancelAfterType,
            INamedTypeSymbol? cancellationTokenType)
        {
            IMethodSymbol methodSymbol = (IMethodSymbol)context.Symbol;

            ImmutableArray<AttributeData> methodAttributes = methodSymbol.GetAttributes();
            if (methodAttributes.IsDefaultOrEmpty)
            {
                return;
            }

            bool hasCancelAfterAttribute = HasCancelAfterAttribute(methodAttributes, cancelAfterType, methodSymbol);

            ImmutableArray<AttributeData> testCaseAttributes = GetTestCaseAttributes(methodAttributes, testCaseType);

            foreach (AttributeData attribute in testCaseAttributes)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                (uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters) =
                    methodSymbol.GetParameterCounts(hasCancelAfterAttribute, cancellationTokenType);

                ImmutableArray<TypedConstant> attributePositionalArguments = attribute.ConstructorArguments.AdjustArguments();

                if (ShouldSkipForSoleObjectArrayParameter(methodSymbol, attributePositionalArguments))
                {
                    return;
                }

                if (attributePositionalArguments.Length < methodRequiredParameters)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestCaseNotEnoughArguments,
                        attribute.ApplicationSyntaxReference.GetLocation(),
                        methodRequiredParameters,
                        attributePositionalArguments.Length));
                }
                else if (methodParamsParameters == 0 &&
                    attributePositionalArguments.Length > methodRequiredParameters + methodOptionalParameters)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestCaseTooManyArguments,
                        attribute.ApplicationSyntaxReference.GetLocation(),
                        methodRequiredParameters + methodOptionalParameters,
                        attributePositionalArguments.Length));
                }
                else
                {
                    context.CancellationToken.ThrowIfCancellationRequested();

                    AnalyzePositionalArgumentsAndParameters(
                        context,
                        attribute,
                        attributePositionalArguments,
                        methodSymbol.Parameters);
                }
            }
        }

        private static bool HasCancelAfterAttribute(ImmutableArray<AttributeData> methodAttributes, INamedTypeSymbol? cancelAfterType, IMethodSymbol methodSymbol)
        {
            return methodAttributes.Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType)) ||
                methodSymbol.ContainingType.GetAllAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType));
        }

        private static ImmutableArray<AttributeData> GetTestCaseAttributes(ImmutableArray<AttributeData> methodAttributes, INamedTypeSymbol testCaseType)
        {
            return methodAttributes
                .Where(a => a.ApplicationSyntaxReference != null
                    && (SymbolEqualityComparer.Default.Equals(a.AttributeClass, testCaseType) ||
                        (a.AttributeClass != null && a.AttributeClass.IsGenericType &&
                        SymbolEqualityComparer.Default.Equals(a.AttributeClass.BaseType, testCaseType))))
                .ToImmutableArray();
        }

        private static bool ShouldSkipForSoleObjectArrayParameter(IMethodSymbol methodSymbol, ImmutableArray<TypedConstant> attributePositionalArguments)
        {
            return IsSoleParameterAnObjectArray(methodSymbol) &&
                (attributePositionalArguments.Length > 1 ||
                 (attributePositionalArguments.Length == 1 && !IsTypeAnObjectArray(attributePositionalArguments[0].Type)));
        }
        private static bool IsSoleParameterAnObjectArray(IMethodSymbol methodSymbol)
        {
            if (methodSymbol.Parameters.Length != 1)
            {
                return false;
            }

            ITypeSymbol parameterType = methodSymbol.Parameters[0].Type;
            return IsTypeAnObjectArray(parameterType);
        }

        private static bool IsTypeAnObjectArray(ITypeSymbol? typeSymbol)
        {
            return typeSymbol != null && typeSymbol.TypeKind == TypeKind.Array &&
                ((IArrayTypeSymbol)typeSymbol).ElementType.SpecialType == SpecialType.System_Object;
        }

        private static (ITypeSymbol type, string name, ITypeSymbol? paramsType) GetParameterType(
            ImmutableArray<IParameterSymbol> methodParameter,
            int position)
        {
            IParameterSymbol parameter = position >= methodParameter.Length ?
                methodParameter[methodParameter.Length - 1] : methodParameter[position];

            ITypeSymbol type = parameter.Type;
            ITypeSymbol? paramsType = null;

            if (parameter.IsParams)
            {
                paramsType = ((IArrayTypeSymbol)parameter.Type).ElementType;
            }

            return (type, parameter.Name, paramsType);
        }

        private static void AnalyzePositionalArgumentsAndParameters(
            SymbolAnalysisContext context,
            AttributeData attribute,
            ImmutableArray<TypedConstant> attributePositionalArguments,
            ImmutableArray<IParameterSymbol> methodParameters)
        {
            for (int i = 0; i < attributePositionalArguments.Length; i++)
            {
                AnalyzePositionalArgument(context, attribute, attributePositionalArguments, methodParameters, i);
            }
        }

        private static void AnalyzePositionalArgument(
            SymbolAnalysisContext context,
            AttributeData attribute,
            ImmutableArray<TypedConstant> attributePositionalArguments,
            ImmutableArray<IParameterSymbol> methodParameters,
            int i)
        {
            TypedConstant attributeArgument = attributePositionalArguments[i];

            if (attributeArgument.Kind == TypedConstantKind.Error && attributeArgument.Type != null)
            {
                return;
            }

            (ITypeSymbol methodParameterType, string methodParameterName, ITypeSymbol? methodParameterParamsType) =
                GetParameterType(methodParameters, i);

            if (methodParameterType.IsTypeParameterAndDeclaredOnMethod())
            {
                return;
            }

            ExpressionSyntax? argumentSyntax = attribute.GetAdjustedArgumentSyntax(i, attributePositionalArguments, context.CancellationToken);

            if (argumentSyntax == null)
            {
                return;
            }

            ITypeSymbol? argumentType = attributeArgument.Type;

            if (i < methodParameters.Length)
            {
                bool argumentTypeMatchesParameterType = attributeArgument.CanAssignTo(
                    methodParameterType,
                    context.Compilation,
                    allowImplicitConversion: true,
                    allowEnumToUnderlyingTypeConversion: true,
                    suppressNullableWarning: argumentSyntax.IsSuppressNullableWarning());

                if (argumentTypeMatchesParameterType)
                {
                    return;
                }
            }

            if (methodParameterParamsType != null)
            {
                bool argumentTypeMatchesElementType = attributeArgument.CanAssignTo(
                    methodParameterParamsType,
                    context.Compilation,
                    allowImplicitConversion: true,
                    allowEnumToUnderlyingTypeConversion: true,
                    suppressNullableWarning: argumentSyntax.IsSuppressNullableWarning());

                if (argumentTypeMatchesElementType)
                {
                    return;
                }
            }

            context.ReportDiagnostic(Diagnostic.Create(NUnitDiagnostics.TestCaseParameterTypeMismatch,
                argumentSyntax.GetLocation(),
                i,
                argumentType == null ? "<null>" : argumentType.ToDisplayString(),
                methodParameterName,
                methodParameterType));

            context.CancellationToken.ThrowIfCancellationRequested();
        }
    }
}
