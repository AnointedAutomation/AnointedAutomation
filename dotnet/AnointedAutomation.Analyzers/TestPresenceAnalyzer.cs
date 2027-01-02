// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0035: report a logic-bearing public type that has no paired <c>*Tests</c> source file in a sibling test
    /// project folder. This is a mechanical presence check; it is opt-in via <c>EnforceTestSufficiency</c> /
    /// <c>anointed_automation.test_sufficiency</c> so it can be scoped to our own projects.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestPresenceAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0035.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule35,
            title: "Logic-bearing type should have a paired test type",
            messageFormat: "Type '{0}' has logic-bearing public members but no paired test file '{1}' was found",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A logic-bearing public type should have a paired *Tests type in the matching test project. Records, generated code and plain data types are exempt. Enable with build_property.EnforceTestSufficiency=true or anointed_automation.test_sufficiency=true.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an enforcement
        /// option it cannot read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                bool enforced = TestSufficiency.IsEnforced(
                    startContext.Options,
                    startContext.Compilation,
                    out ImmutableArray<Diagnostic> diagnostics);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });

                if (!enforced)
                {
                    return;
                }

                startContext.RegisterSymbolAction(nodeContext => Analyze(nodeContext), SymbolKind.NamedType);
            });
        }

        private static void Analyze(SymbolAnalysisContext context)
        {
            INamedTypeSymbol symbol = (INamedTypeSymbol)context.Symbol;
            if (symbol.DeclaredAccessibility != Accessibility.Public || symbol.ContainingType != null)
            {
                return;
            }

            if (TestSufficiency.IsExempt(symbol))
            {
                return;
            }

            if (AnalyzerOptionsReader.IsTestProject(context.Options, context.Compilation))
            {
                return;
            }

            if (!HasLogicBearingPublicMember(symbol))
            {
                return;
            }

            string expectedFile = symbol.Name + "Tests.cs";
            if (context.Options.AdditionalFiles.Any(additional =>
                    string.Equals(Path.GetFileName(additional.Path), expectedFile, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            Location location = symbol.Locations.Length > 0 ? symbol.Locations[0] : Location.None;
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, symbol.Name, expectedFile));
        }

        private static bool HasLogicBearingPublicMember(INamedTypeSymbol symbol)
        {
            return symbol.GetMembers().Any(member => TestSufficiency.IsLogicBearingMember(member));
        }


    }
}
