// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0020: report a logic-bearing public type that has no paired <c>*Tests</c> source file in a sibling test
    /// project folder. This is a mechanical presence check; it is opt-in via <c>EnforceTestSufficiency</c> /
    /// <c>anointed_automation.test_sufficiency</c> so it can be scoped to our own projects.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestPresenceAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0021.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule21,
            title: "Logic-bearing type should have a paired test type",
            messageFormat: "Type '{0}' has logic-bearing public members but no paired test file '{1}' was found",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A logic-bearing public type should have a paired *Tests type in the matching test project. Records, generated code and plain data types are exempt. Enable with build_property.EnforceTestSufficiency=true or anointed_automation.test_sufficiency=true.",
            helpLinkUri: HelpLink);

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                if (!TestSufficiency.IsEnforced(startContext.Options, startContext.Compilation))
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

            if (!HasLogicBearingPublicMember(symbol))
            {
                return;
            }

            string expectedFile = symbol.Name + "Tests.cs";
            if (HasPairedTestFile(symbol, expectedFile))
            {
                return;
            }

            Location location = symbol.Locations.Length > 0 ? symbol.Locations[0] : Location.None;
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, symbol.Name, expectedFile));
        }

        private static bool HasLogicBearingPublicMember(INamedTypeSymbol symbol)
        {
            foreach (ISymbol member in symbol.GetMembers())
            {
                if (TestSufficiency.IsLogicBearingMember(member))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasPairedTestFile(INamedTypeSymbol symbol, string expectedFile)
        {
            string? pairedPath = FindPairedTestFile(symbol, expectedFile);
            if (pairedPath == null)
            {
                return false;
            }

            string text;
            try
            {
                text = File.ReadAllText(pairedPath);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }

            foreach (ISymbol member in symbol.GetMembers())
            {
                if (!TestSufficiency.IsLogicBearingMember(member))
                {
                    continue;
                }

                string name = member.Name;
                if (name.Length == 0)
                {
                    continue;
                }

                if (text.IndexOf(name, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static string? FindPairedTestFile(INamedTypeSymbol symbol, string expectedFile)
        {
            foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
            {
                string? sourcePath = reference.SyntaxTree.FilePath;
                if (string.IsNullOrEmpty(sourcePath))
                {
                    continue;
                }

                string? projectDir = Path.GetDirectoryName(sourcePath);
                if (projectDir == null)
                {
                    continue;
                }

                string? solutionDir = Path.GetDirectoryName(projectDir);
                if (solutionDir == null)
                {
                    continue;
                }

                string projectName = Path.GetFileName(projectDir);
                string testProjectDir = Path.Combine(solutionDir, projectName + ".Tests");
                string candidate = Path.Combine(testProjectDir, expectedFile);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                string alt = Path.Combine(testProjectDir, symbol.Name + "Test.cs");
                if (File.Exists(alt))
                {
                    return alt;
                }
            }

            return null;
        }
    }
}
