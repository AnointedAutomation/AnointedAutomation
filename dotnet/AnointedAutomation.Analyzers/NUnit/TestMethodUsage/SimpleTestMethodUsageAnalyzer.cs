// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestMethodUsage/TestMethodUsageAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.TestMethodUsage
{
    /// <summary>
    /// AA0127: a simple test method has parameters that no parameter data source supplies.
    /// </summary>
    /// <summary>
    /// AA0127: a simple test method has parameters that no parameter data source supplies.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SimpleTestMethodUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor simpleTestHasParameters =
            DiagnosticDescriptorCreator.Create(
                id: DiagnosticIds.Rule127,
                title: TestMethodUsageAnalyzerConstants.SimpleTestMethodHasParametersTitle,
                messageFormat: TestMethodUsageAnalyzerConstants.SimpleTestMethodHasParametersMessage,
                category: Categories.AnointedNUnit,
                defaultSeverity: DiagnosticSeverity.Error,
                description: TestMethodUsageAnalyzerConstants.SimpleTestMethodHasParametersDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0127.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(simpleTestHasParameters);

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
            INamedTypeSymbol? testCaseType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseAttribute);
            INamedTypeSymbol? testType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestAttribute);

            if (testCaseType == null || testType == null)
            {
                return;
            }

            INamedTypeSymbol? cancelAfterType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
            INamedTypeSymbol? cancellationTokenType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

            context.RegisterSymbolAction(
                symbolContext => AnalyzeMethod(symbolContext, cancelAfterType, cancellationTokenType),
                SymbolKind.Method);
        }

        private static void AnalyzeMethod(
            SymbolAnalysisContext context,
            INamedTypeSymbol? cancelAfterType,
            INamedTypeSymbol? cancellationTokenType)
        {
            IMethodSymbol methodSymbol = (IMethodSymbol)context.Symbol;
            ImmutableArray<AttributeData> methodAttributes = methodSymbol.GetAttributes();

            bool hasITestBuilderAttribute = methodAttributes.Any(a => a.DerivesFromITestBuilder(context.Compilation));
            if (hasITestBuilderAttribute)
            {
                return;
            }

            AttributeData? simpleTestBuilderAttribute = methodAttributes.FirstOrDefault(a => a.DerivesFromISimpleTestBuilder(context.Compilation));
            if (simpleTestBuilderAttribute != null)
            {
                ImmutableArray<IParameterSymbol> parameters = methodSymbol.Parameters;
                int testMethodParameters = parameters.Length;
                int parametersMarkedWithIParameterDataSourceAttribute =
                    parameters.Count(p => HasIParameterDataSourceAttribute(context.Compilation, p.GetAttributes()));
                bool hasCancellationToken = parameters.Length > 0
                    && SymbolEqualityComparer.Default.Equals(parameters[parameters.Length - 1].Type, cancellationTokenType);
                bool hasCancelAfterAttribute = methodAttributes.Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType))
                    || methodSymbol.ContainingType.GetAllAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType));
                int implicitParameters = hasCancelAfterAttribute && hasCancellationToken ? 1 : 0;

                if (testMethodParameters > implicitParameters
                    && parametersMarkedWithIParameterDataSourceAttribute + implicitParameters < testMethodParameters)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        simpleTestHasParameters,
                        simpleTestBuilderAttribute.ApplicationSyntaxReference.GetLocation(),
                        testMethodParameters,
                        parametersMarkedWithIParameterDataSourceAttribute + implicitParameters));
                }
            }
        }

        private static bool HasIParameterDataSourceAttribute(Compilation compilation, ImmutableArray<AttributeData> attributes)
        {
            return attributes.Any(a => a.DerivesFromIParameterDataSource(compilation));
        }
    }
}
