// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestMethodAccessibilityLevel/TestMethodAccessibilityLevelAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.TestMethodAccessibilityLevel
{
    /// <summary>
    /// AA0126: test and setup/teardown methods must be public (or protected for setup/teardown).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestMethodAccessibilityLevelAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor testMethodIsNotPublic = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.TestMethodIsNotPublic,
            title: TestMethodAccessibilityLevelConstants.TestMethodIsNotPublicTitle,
            messageFormat: TestMethodAccessibilityLevelConstants.TestMethodIsNotPublicMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: TestMethodAccessibilityLevelConstants.TestMethodIsNotPublicDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0126.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(testMethodIsNotPublic);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
        }

        private static void AnalyzeMethod(SymbolAnalysisContext context)
        {
            IMethodSymbol methodSymbol = (IMethodSymbol)context.Symbol;

            if (RequiresPublicAccessibility(context.Compilation, methodSymbol))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    testMethodIsNotPublic,
                    methodSymbol.Locations[0]));
            }
        }

        private static bool RequiresPublicAccessibility(Compilation compilation, IMethodSymbol methodSymbol)
        {
            if (IsTestMethod(compilation, methodSymbol))
            {
                return methodSymbol.DeclaredAccessibility != Accessibility.Public;
            }

            return IsSetUpTearDownMethod(compilation, methodSymbol)
                && methodSymbol.DeclaredAccessibility != Accessibility.Public
                && methodSymbol.DeclaredAccessibility != Accessibility.Protected;
        }

        private static bool IsTestMethod(Compilation compilation, IMethodSymbol methodSymbol)
        {
            return methodSymbol.GetAttributes().Any(a => a.IsTestMethodAttribute(compilation));
        }

        private static bool IsSetUpTearDownMethod(Compilation compilation, IMethodSymbol methodSymbol)
        {
            return methodSymbol.GetAttributes().Any(a => a.IsSetUpOrTearDownMethodAttribute(compilation));
        }
    }
}
