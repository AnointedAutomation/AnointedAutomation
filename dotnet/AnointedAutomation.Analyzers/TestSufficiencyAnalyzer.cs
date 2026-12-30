// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0020: a source file that declares tests must carry the theoretical-foundations checklist, with every method
    /// marked Met (with evidence) or N/A (with an allowed reason). Plain objects, DTOs, records and generated code are
    /// exempt. Tooling computes the mechanical items (coverage, mutation score, MC/DC, determinism); the checklist
    /// carries the judgment items and links the tool reports.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class TestSufficiencyAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0020.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule20,
            title: "Missing theoretical-foundations test checklist",
            messageFormat: "Test file '{0}' declares tests but does not carry the theoretical-foundations checklist (Met or N/A for every method)",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A file that declares tests ([Fact], [Theory] or [Test]) must carry the theoretical-foundations checklist, with every method marked Met or N/A with an allowed reason. Generated code and exempt (pure data) types are skipped.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// The marker that must appear in a test file's checklist.
        /// </summary>
        public const string ChecklistMarker = "A1 falsifiable assertions";

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the syntax tree action that checks test files for the checklist.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxTreeAction(AnalyzeTree);
        }

        private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
        {
            if (GeneratedCode.IsGenerated(context.Tree))
            {
                return;
            }

            SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
            bool hasTests = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Any(method => method.AttributeLists
                    .SelectMany(list => list.Attributes)
                    .Any(attr => IsTestAttribute(attr.Name.ToString())));

            if (!hasTests)
            {
                return;
            }

            string text = root.ToFullString();
            if (text.IndexOf(ChecklistMarker, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return;
            }

            // Report on the first test method.
            MethodDeclarationSyntax? firstTest = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(method => method.AttributeLists
                    .SelectMany(list => list.Attributes)
                    .Any(attr => IsTestAttribute(attr.Name.ToString())));

            Location location = firstTest != null ? firstTest.Identifier.GetLocation() : root.GetLocation();
            string fileName = context.Tree.FilePath;
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = "test file";
            }
            else
            {
                fileName = System.IO.Path.GetFileName(fileName);
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, location, fileName));
        }

        private static bool IsTestAttribute(string name)
        {
            return string.Equals(name, "Fact", StringComparison.Ordinal)
                || string.Equals(name, "Theory", StringComparison.Ordinal)
                || string.Equals(name, "Test", StringComparison.Ordinal)
                || name.EndsWith(".Fact", StringComparison.Ordinal)
                || name.EndsWith(".Theory", StringComparison.Ordinal)
                || name.EndsWith(".Test", StringComparison.Ordinal);
        }
    }

}
