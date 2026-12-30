// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestFixtureShouldBeAbstract/TestFixtureShouldBeAbstractAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.TestFixtureShouldBeAbstract
{
    /// <summary>
    /// AA0134: a base TestFixture should be abstract.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestFixtureShouldBeAbstractAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor testFixtureIsNotAbstract = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.BaseTestFixtureIsNotAbstract,
            title: TestFixtureShouldBeAbstractConstants.Title,
            messageFormat: TestFixtureShouldBeAbstractConstants.Message,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Warning,
            description: TestFixtureShouldBeAbstractConstants.Description);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0134.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(testFixtureIsNotAbstract);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                HashSet<INamedTypeSymbol> baseClasses = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
                CheckNamespace(baseClasses, startContext.Compilation.Assembly, startContext.Compilation.GlobalNamespace);

                startContext.RegisterSymbolAction(symbolContext =>
                {
                    INamedTypeSymbol namedType = (INamedTypeSymbol)symbolContext.Symbol;
                    if (!namedType.IsAbstract &&
                        baseClasses.Contains(namedType) &&
                        namedType.IsTestFixture(startContext.Compilation))
                    {
                        symbolContext.ReportDiagnostic(Diagnostic.Create(
                            testFixtureIsNotAbstract,
                            namedType.Locations[0],
                            namedType.Name));
                    }
                }, SymbolKind.NamedType);
            });
        }

        private static void CheckNamespaces(HashSet<INamedTypeSymbol> baseClasses, IAssemblySymbol assembly, IEnumerable<INamespaceSymbol> namespaces)
        {
            foreach (INamespaceSymbol @namespace in namespaces)
            {
                CheckNamespace(baseClasses, assembly, @namespace);
            }
        }

        private static void CheckNamespace(HashSet<INamedTypeSymbol> baseClasses, IAssemblySymbol assembly, INamespaceSymbol @namespace)
        {
            // Check child namespaces
            CheckNamespaces(baseClasses, assembly, @namespace.GetNamespaceMembers());

            if (@namespace.ContainingNamespace != null
                && !SymbolEqualityComparer.Default.Equals(@namespace.ContainingAssembly, assembly))
            {
                // Namespace is not defined in my assembly.
                return;
            }

            ImmutableArray<INamedTypeSymbol> namedTypeSymbols = @namespace.GetTypeMembers();

            if (namedTypeSymbols.Length == 0)
            {
                return;
            }

            IEnumerable<INamedTypeSymbol> classDefinitions = namedTypeSymbols
                .Where(t => t.IsReferenceType
                    && SymbolEqualityComparer.Default.Equals(t.ContainingAssembly, assembly));

            IEnumerable<INamedTypeSymbol> baseClassDefinitions = classDefinitions
                .Where(t => t.BaseType != null && t.BaseType.SpecialType != SpecialType.System_Object)
                .Select(t => t.BaseType!)
                .Select(t => t.IsGenericType ? t.ConstructedFrom : t);
            baseClasses.UnionWith(baseClassDefinitions);
        }
    }
}
