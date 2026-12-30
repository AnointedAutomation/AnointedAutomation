// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0023: report a method whose block body is identical to an earlier method's within the same type declaration,
    /// including all partial parts, up to a consistent renaming of variable and parameter names. It replaces the
    /// SonarAnalyzer S4144 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IdenticalMethodBodyAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Whether literals of the same type are normalized to one placeholder. A whole word true or false; default false.
        /// </summary>
        public const string IgnoreLiteralsKey = "aa0023.ignore_literals";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0023.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule23,
            title: "Identical method body",
            messageFormat: "'{0}' has the same body as '{1}'. Call '{1}' or merge them{2}.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Within one type declaration, two non-constructor, non-accessor methods with block bodies of at least two statements match when the bodies are equivalent after consistent alpha-renaming of local variables, parameters, lambda parameters and pattern variables (trivia ignored) and the parameter counts match. Each parameter maps to the same placeholder position in both, so swapped use of two parameters differs; member, type and method names stay. Literals are compared by default; aa0023.ignore_literals normalizes literals of one type to one placeholder. The message adds ' (same logic, different variable names)' when renaming was needed. Every method after the first in declaration order is reported: call the shared implementation or merge the methods. Constructors, accessors, expression-bodied methods and generated code are skipped.",
            helpLinkUri: HelpLink,
            "CompilationEnd");

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers a syntax node action over method declarations, grouped by containing type, so partial parts
        /// declared across files are compared together, and reports at compilation end.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                Dictionary<INamedTypeSymbol, List<MethodEntry>> collected = new(SymbolEqualityComparer.Default);
                object gate = new();
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);

                startContext.RegisterSyntaxNodeAction(nodeContext => TryCollectMethod(nodeContext, collected, gate, reader), SyntaxKind.MethodDeclaration);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }

                    List<KeyValuePair<INamedTypeSymbol, List<MethodEntry>>> snapshot;
                    lock (gate)
                    {
                        snapshot = collected.ToList();
                    }

                    foreach (KeyValuePair<INamedTypeSymbol, List<MethodEntry>> item in snapshot)
                    {
                        AnalyzeTypeMethods(endContext, item.Value);
                    }
                });
            });
        }

        private sealed class MethodEntry
        {
            public MethodEntry(MethodDeclarationSyntax declaration, IMethodSymbol symbol, Location location, CloneNormalizer.NormalizedBody body)
            {
                Declaration = declaration;
                Symbol = symbol;
                Location = location;
                Body = body;
            }

            public CloneNormalizer.NormalizedBody Body { get; }

            public MethodDeclarationSyntax Declaration { get; }

            public Location Location { get; }

            public IMethodSymbol Symbol { get; }
        }

        private static void TryCollectMethod(
            SyntaxNodeAnalysisContext nodeContext,
            Dictionary<INamedTypeSymbol, List<MethodEntry>> collected,
            object gate,
            AnalyzerOptionsReader reader)
        {
            if (!(nodeContext.Node is MethodDeclarationSyntax method) || method.Body == null || method.Body.Statements.Count < 2)
            {
                return;
            }

            if (GeneratedCode.IsGenerated(method.SyntaxTree))
            {
                return;
            }

            IMethodSymbol? symbol = nodeContext.SemanticModel.GetDeclaredSymbol(method, nodeContext.CancellationToken) as IMethodSymbol;
            if (symbol == null || symbol.MethodKind != MethodKind.Ordinary)
            {
                return;
            }

            bool ignoreLiterals = reader.GetBool(method.SyntaxTree, IgnoreLiteralsKey, defaultValue: false);
            Dictionary<ISymbol, string> parameterPlaceholders = CloneNormalizer.ParameterPlaceholders(symbol);
            CloneNormalizer.NormalizedBody body = CloneNormalizer.Normalize(
                method.Body,
                nodeContext.SemanticModel,
                ignoreLiterals,
                parameterPlaceholders,
                nodeContext.CancellationToken);

            INamedTypeSymbol type = symbol.ContainingType;
            Location location = method.Identifier.GetLocation();
            lock (gate)
            {
                if (!collected.TryGetValue(type, out List<MethodEntry>? list))
                {
                    list = new();
                    collected[type] = list;
                }

                list.Add(new MethodEntry(method, symbol, location, body));
            }
        }

        private static void AnalyzeTypeMethods(CompilationAnalysisContext context, List<MethodEntry> methods)
        {
            if (methods.Count < 2)
            {
                return;
            }

            // Declaration order is source position; partial parts may arrive out of order.
            methods.Sort((left, right) =>
            {
                int file = string.Compare(left.Declaration.SyntaxTree.FilePath, right.Declaration.SyntaxTree.FilePath, StringComparison.Ordinal);
                return file != 0 ? file : left.Declaration.Identifier.SpanStart.CompareTo(right.Declaration.Identifier.SpanStart);
            });

            List<MethodEntry> representatives = new();
            foreach (MethodEntry method in methods)
            {
                MethodEntry? earlier = FindEarlierMatch(representatives, method, out bool renamed);
                if (earlier != null)
                {
                    string suffix = renamed ? "." + CloneNormalizer.RenameSuffix : string.Empty;
                    context.ReportDiagnostic(Diagnostic.Create(Rule, method.Location, method.Symbol.Name, earlier.Symbol.Name, suffix));
                }
                else
                {
                    representatives.Add(method);
                }
            }
        }

        private static MethodEntry? FindEarlierMatch(List<MethodEntry> representatives, MethodEntry method, out bool renamed)
        {
            foreach (MethodEntry representative in representatives)
            {
                if (IsIdentical(representative, method, out renamed))
                {
                    return representative;
                }
            }

            renamed = false;
            return null;
        }

        private static bool IsIdentical(MethodEntry first, MethodEntry second, out bool renamed)
        {
            renamed = false;
            if (first.Symbol.Parameters.Length != second.Symbol.Parameters.Length)
            {
                return false;
            }

            if (!first.Body.Comparison.SequenceEqual(second.Body.Comparison, StringComparer.Ordinal))
            {
                return false;
            }

            renamed = !first.Body.Spelling.SequenceEqual(second.Body.Spelling, StringComparer.Ordinal);
            return true;
        }
    }
}
