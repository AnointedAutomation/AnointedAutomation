// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/ParallelizableUsage/ParallelizableUsageAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0108, AA0109 and AA0110: report invalid uses of the ParallelizableAttribute (ParallelScope.Self on assembly
    /// level, ParallelScope.Children on a non-parameterized test method, ParallelScope.Fixtures on a test method).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ParallelizableUsageAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0108, AA0109 and AA0110.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            NUnitDiagnostics.ParallelScopeSelfNoEffectOnAssembly,
            NUnitDiagnostics.ParallelScopeChildrenOnNonParameterizedTestMethod,
            NUnitDiagnostics.ParallelScopeFixturesOnTestMethod);

        /// <summary>
        /// Registers the compilation and symbol actions that analyze ParallelizableAttribute usage.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(AnalyzeCompilationStart);
            context.RegisterCompilationAction(AnalyzeCompilation);
        }

        private static void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            INamedTypeSymbol? parallelizableAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeParallelizableAttribute);
            if (parallelizableAttribute == null)
            {
                return;
            }

            context.RegisterSymbolAction(symbolContext => AnalyzeMethod(symbolContext, parallelizableAttribute), SymbolKind.Method);
        }

        private static void AnalyzeCompilation(CompilationAnalysisContext context)
        {
            INamedTypeSymbol? parallelizableAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeParallelizableAttribute);
            if (parallelizableAttribute == null)
            {
                return;
            }

            if (!TryGetAttributeEnumValue(context.Compilation.Assembly, parallelizableAttribute,
                out int enumValue,
                out AttributeData? attributeData))
            {
                return;
            }

            if (HasExactFlag(enumValue, ParallelScope.Self))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.ParallelScopeSelfNoEffectOnAssembly,
                    attributeData!.ApplicationSyntaxReference.GetLocation()));
            }
        }

        private static void AnalyzeMethod(SymbolAnalysisContext context, INamedTypeSymbol parallelizableAttribute)
        {
            if (!TryGetAttributeEnumValue(context.Symbol, parallelizableAttribute,
                out int enumValue,
                out AttributeData? attributeData))
            {
                return;
            }

            IMethodSymbol methodSymbol = (IMethodSymbol)context.Symbol;

            if (HasFlag(enumValue, ParallelScope.Children))
            {
                if (IsNonParameterizedTestMethod(context, methodSymbol))
                {
                    context.ReportDiagnostic(Diagnostic.Create(NUnitDiagnostics.ParallelScopeChildrenOnNonParameterizedTestMethod,
                        attributeData!.ApplicationSyntaxReference.GetLocation()));
                }
            }
            else if (HasFlag(enumValue, ParallelScope.Fixtures))
            {
                context.ReportDiagnostic(Diagnostic.Create(NUnitDiagnostics.ParallelScopeFixturesOnTestMethod,
                    attributeData!.ApplicationSyntaxReference.GetLocation()));
            }
        }

        private static bool TryGetAttributeEnumValue(ISymbol symbol, INamedTypeSymbol parallelizableAttributeType,
            out int enumValue,
            out AttributeData? attributeData)
        {
            enumValue = 0;
            attributeData = symbol.GetAttributes()
                .FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, parallelizableAttributeType));

            if (attributeData == null || attributeData.ApplicationSyntaxReference == null)
            {
                return false;
            }

            int? optionalEnumValue = GetOptionalEnumValue(attributeData);
            if (optionalEnumValue == null)
            {
                return false;
            }

            enumValue = optionalEnumValue.Value;
            return true;
        }

        private static int? GetOptionalEnumValue(AttributeData attributeData)
        {
            ImmutableArray<TypedConstant> attributePositionalArguments = attributeData.ConstructorArguments;
            bool noExplicitEnumArgument = attributePositionalArguments.Length == 0;
            if (noExplicitEnumArgument)
            {
                return ParallelScope.Self;
            }

            TypedConstant arg = attributePositionalArguments[0];
            return arg.Value as int?;
        }

        private static bool IsNonParameterizedTestMethod(SymbolAnalysisContext context, IMethodSymbol methodSymbol)
        {
            bool noParameters = methodSymbol.Parameters.IsEmpty;
            bool noITestBuilders = !methodSymbol.GetAttributes().Any(a => a.DerivesFromITestBuilder(context.Compilation));

            return noParameters && noITestBuilders;
        }

        private static bool HasFlag(int enumValue, int flag)
            => (enumValue & flag) == flag;

        private static bool HasExactFlag(int enumValue, int flag)
            => enumValue == flag;

        private static class ParallelScope
        {
            internal const int Self = 1;
            internal const int Children = 256;
            internal const int Fixtures = 512;
        }
    }
}
