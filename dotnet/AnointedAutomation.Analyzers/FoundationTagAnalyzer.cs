// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0036: report a test method that has no foundation reference. A foundation is an attribute whose name is
    /// <c>Foundation</c>/<c>FoundationAttribute</c> or an XML doc comment containing a <c>&lt;foundation&gt;</c> tag.
    /// Opt-in via <c>EnforceTestSufficiency</c> / <c>anointed_automation.test_sufficiency</c>.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FoundationTagAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0036.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule36,
            title: "Test method should declare a foundation",
            messageFormat: "Test method '{0}' has no foundation reference (add [Foundation(\"...\")] or a <foundation> doc tag)",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A test method should name the spec, law, issue or file:line that its expected value comes from. Enable with build_property.EnforceTestSufficiency=true or anointed_automation.test_sufficiency=true.",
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

                startContext.RegisterSymbolAction(nodeContext => Analyze(nodeContext), SymbolKind.Method);
            });
        }

        private static void Analyze(SymbolAnalysisContext context)
        {
            IMethodSymbol method = (IMethodSymbol)context.Symbol;
            if (method.DeclaredAccessibility != Accessibility.Public || method.MethodKind != MethodKind.Ordinary)
            {
                return;
            }

            if (!IsTestMethod(method))
            {
                return;
            }

            if (HasFoundation(method))
            {
                return;
            }

            Location location = method.Locations.Length > 0 ? method.Locations[0] : Location.None;
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, method.Name));
        }

        private static bool HasFoundation(IMethodSymbol method)
        {
            if (method.GetAttributes().Any(attribute =>
            {
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    return false;
                }

                string? name = attributeClass.Name;
                return string.Equals(name, "FoundationAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "Foundation", StringComparison.Ordinal);
            }))
            {
                return true;
            }

            string? xml = method.GetDocumentationCommentXml(expandIncludes: false, cancellationToken: default);
            if (xml != null && xml.IndexOf("<foundation", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return false;
        }

        private static bool IsTestMethod(IMethodSymbol method)
        {
            return method.GetAttributes().Any(attribute =>
            {
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    return false;
                }

                string? name = attributeClass.Name;
                return string.Equals(name, "FactAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "Fact", StringComparison.Ordinal)
                    || string.Equals(name, "TheoryAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "Theory", StringComparison.Ordinal)
                    || string.Equals(name, "TestMethodAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "Test", StringComparison.Ordinal)
                    || string.Equals(name, "TestAttribute", StringComparison.Ordinal);
            });
        }
    }
}
