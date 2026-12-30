// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/OneTimeSetUpTearDownMustBeStatic/OneTimeSetUpTearDownMustBeStaticAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.OneTimeSetUpTearDownMustBeStatic
{
    /// <summary>
    /// AA0139: OneTimeSetUp and OneTimeTearDown methods must be static on an InstancePerTestCase fixture.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OneTimeSetUpTearDownMustBeStaticAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.OneTimeSetUpTearDownMustBeStatic,
            title: OneTimeSetUpTearDownMustBeStaticConstants.Title,
            messageFormat: OneTimeSetUpTearDownMustBeStaticConstants.Message,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: OneTimeSetUpTearDownMustBeStaticConstants.Description);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0139.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(descriptor);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        private static void AnalyzeType(SymbolAnalysisContext context)
        {
            INamedTypeSymbol? typeSymbol = (INamedTypeSymbol)context.Symbol;

            if (!typeSymbol.IsInstancePerTestCaseFixture(context.Compilation))
                return;

            foreach (IMethodSymbol method in typeSymbol.GetMembers().OfType<IMethodSymbol>())
            {
                if (!method.IsStatic && HasOneTimeSetUpOrTearDownAttribute(method, context.Compilation))
                {
                    context.ReportDiagnostic(Diagnostic.Create(descriptor, method.Locations[0]));
                }
            }
        }

        private static bool HasOneTimeSetUpOrTearDownAttribute(IMethodSymbol method, Compilation compilation)
        {
            for (IMethodSymbol? current = method; current != null; current = current.OverriddenMethod)
            {
                if (current.GetAttributes().Any(attribute =>
                    attribute.AttributeClass.IsType(NUnitFrameworkConstants.FullNameOfTypeOneTimeSetUpAttribute, compilation) ||
                    attribute.AttributeClass.IsType(NUnitFrameworkConstants.FullNameOfTypeOneTimeTearDownAttribute, compilation)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
