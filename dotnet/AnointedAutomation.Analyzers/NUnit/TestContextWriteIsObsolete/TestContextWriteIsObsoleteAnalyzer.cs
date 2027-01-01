// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestContextWriteIsObsolete/TestContextWriteIsObsoleteAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.TestContextWriteIsObsolete
{
    /// <summary>
    /// AA0133: the Write methods on TestContext are obsolete.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class TestContextWriteIsObsoleteAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.TestContextWriteIsObsolete,
            title: TestContextWriteIsObsoleteAnalyzerConstants.Title,
            messageFormat: TestContextWriteIsObsoleteAnalyzerConstants.Message,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Warning,
            description: TestContextWriteIsObsoleteAnalyzerConstants.Description);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0133.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(descriptor);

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
            INamedTypeSymbol? testContextType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestContext);
            if (testContextType == null)
            {
                return;
            }

            context.RegisterOperationAction(context => AnalyzeInvocation(testContextType, context), OperationKind.Invocation);
        }

        private static void AnalyzeInvocation(INamedTypeSymbol testContextType, OperationAnalysisContext context)
        {
            if (context.Operation is not IInvocationOperation invocationOperation)
                return;

            // TestContext.Write methods are static methods
            if (invocationOperation.Instance != null)
                return;

            IMethodSymbol targetMethod = invocationOperation.TargetMethod;

            if (!targetMethod.ReturnsVoid)
                return;

            context.CancellationToken.ThrowIfCancellationRequested();

            if (!SymbolEqualityComparer.Default.Equals(targetMethod.ContainingType, testContextType))
                return;

            if (string.Equals(targetMethod.Name, NUnitFrameworkConstants.NameOfWrite, System.StringComparison.Ordinal) ||
                string.Equals(targetMethod.Name, NUnitFrameworkConstants.NameOfWriteLine, System.StringComparison.Ordinal))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    descriptor,
                    invocationOperation.Syntax.GetLocation()));
            }
        }
    }
}
