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
    /// including all partial parts. It replaces the SonarAnalyzer S4144 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IdenticalMethodBodyAnalyzer : DiagnosticAnalyzer
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0023.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule23,
            title: "Identical method body",
            messageFormat: "'{0}' has the same body as '{1}'. Call '{1}' or merge them.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Within one type declaration, two non-constructor, non-accessor methods with block bodies of at least two statements match when the bodies are equivalent (trivia ignored), the parameter counts match, and the parameters have the same names in the same positions. Every method after the first in declaration order is reported: call the shared implementation or merge the methods. Constructors, accessors, expression-bodied methods and generated code are skipped.",
            helpLinkUri: HelpLink,
            "CompilationEnd");

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule. It has no options, so there is no AA9000 descriptor.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule);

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

                startContext.RegisterSyntaxNodeAction(nodeContext => TryCollectMethod(nodeContext, collected, gate), SyntaxKind.MethodDeclaration);

                startContext.RegisterCompilationEndAction(endContext =>
                {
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
            public MethodDeclarationSyntax Declaration { get; }
            public IMethodSymbol Symbol { get; }
            public Location Location { get; }

            public MethodEntry(MethodDeclarationSyntax declaration, IMethodSymbol symbol, Location location)
            {
                Declaration = declaration;
                Symbol = symbol;
                Location = location;
            }
        }

        private static void TryCollectMethod(SyntaxNodeAnalysisContext nodeContext, Dictionary<INamedTypeSymbol, List<MethodEntry>> collected, object gate)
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

            INamedTypeSymbol type = symbol.ContainingType;
            Location location = method.Identifier.GetLocation();
            lock (gate)
            {
                if (!collected.TryGetValue(type, out List<MethodEntry>? list))
                {
                    list = new();
                    collected[type] = list;
                }

                list.Add(new MethodEntry(method, symbol, location));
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
                MethodEntry? earlier = FindEarlierMatch(representatives, method);
                if (earlier != null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, method.Location, method.Symbol.Name, earlier.Symbol.Name));
                }
                else
                {
                    representatives.Add(method);
                }
            }
        }

        private static MethodEntry? FindEarlierMatch(List<MethodEntry> representatives, MethodEntry method)
        {
            return representatives.FirstOrDefault(representative => IsIdentical(representative, method));
        }

        private static bool IsIdentical(MethodEntry first, MethodEntry second)
        {
            if (first.Symbol.Parameters.Length != second.Symbol.Parameters.Length)
            {
                return false;
            }

            for (int i = 0; i < first.Symbol.Parameters.Length; i++)
            {
                if (!string.Equals(first.Symbol.Parameters[i].Name, second.Symbol.Parameters[i].Name, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return SyntaxFactory.AreEquivalent(first.Declaration.Body, second.Declaration.Body, topLevel: false);
        }
    }
}
