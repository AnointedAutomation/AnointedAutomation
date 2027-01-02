// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0025: report a string literal that appears at least the configured number of times within one named type,
    /// once at its first occurrence. It replaces the SonarAnalyzer S1192 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DuplicateStringLiteralAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The number of copies that make a string literal duplicated. A whole number from 2 to 1000; default 3.
        /// </summary>
        public const string MinOccurrencesKey = "aa0025.min_occurrences";

        /// <summary>The minimum copies when <see cref="MinOccurrencesKey"/> is not set.</summary>
        public const int DefaultMinOccurrences = 3;

        /// <summary>
        /// The shortest literal length that is counted. A whole number from 1 to 1000; default 5.
        /// </summary>
        public const string MinLengthKey = "aa0025.min_length";

        /// <summary>The minimum length when <see cref="MinLengthKey"/> is not set.</summary>
        public const int DefaultMinLength = 5;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0025.md";

        private static readonly (int Minimum, int Maximum) MinLengthRange = (1, 1000);
        private static readonly (int Minimum, int Maximum) MinOccurrencesRange = (2, 1000);

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule25,
            title: "Move duplicated string literals to a const",
            messageFormat: "The literal \"{0}\" appears {1} times. Move it to a const.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "A string literal repeated within one named type is easy to change in one place and miss in another. Move its value to a const and use the const everywhere.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers one symbol start action per named type and collects its string literals.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSymbolStartAction(
                    symbolStartContext =>
                    {
                        INamedTypeSymbol type = (INamedTypeSymbol)symbolStartContext.Symbol;
                        List<Occurrence> occurrences = new List<Occurrence>();
                        symbolStartContext.RegisterSyntaxNodeAction(
                            nodeContext => Collect(nodeContext, type, reader, occurrences),
                            SyntaxKind.StringLiteralExpression);
                        symbolStartContext.RegisterSymbolEndAction(endContext => Report(endContext, occurrences));
                    },
                    SymbolKind.NamedType);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Collect(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol type,
            AnalyzerOptionsReader reader,
            List<Occurrence> occurrences)
        {
            SyntaxTree tree = context.Node.SyntaxTree;
            if (GeneratedCode.IsGenerated(tree))
            {
                return;
            }

            LiteralExpressionSyntax literal = (LiteralExpressionSyntax)context.Node;
            if (!IsOwnedBy(type, literal, context.SemanticModel, context.CancellationToken) || IsSkipped(literal))
            {
                return;
            }

            int minLength = reader.GetInt(tree, MinLengthKey, DefaultMinLength, MinLengthRange);
            int minOccurrences = reader.GetInt(tree, MinOccurrencesKey, DefaultMinOccurrences, MinOccurrencesRange);
            string value = literal.Token.ValueText;
            if (value.Length < minLength)
            {
                return;
            }

            lock (occurrences)
            {
                occurrences.Add(new Occurrence(value, literal.GetLocation(), tree, literal.SpanStart, minOccurrences));
            }
        }

        private static bool IsOwnedBy(INamedTypeSymbol type, LiteralExpressionSyntax literal, SemanticModel model, CancellationToken token)
        {
            for (SyntaxNode? current = literal.Parent; current != null; current = current.Parent)
            {
                switch (current)
                {
                    case TypeDeclarationSyntax declaration:
                        return SymbolEqualityComparer.Default.Equals(model.GetDeclaredSymbol(declaration, token), type);
                }
            }

            return false;
        }

        private static bool IsSkipped(LiteralExpressionSyntax literal)
        {
            for (SyntaxNode? current = literal.Parent; current != null; current = current.Parent)
            {
                switch (current)
                {
                    case AttributeSyntax:
                    case InterpolatedStringExpressionSyntax:
                    case CaseSwitchLabelSyntax:
                    case ConstantPatternSyntax:
                        return true;
                    case InvocationExpressionSyntax invocation:
                        if (IsNameOf(invocation))
                        {
                            return true;
                        }

                        break;
                    case VariableDeclaratorSyntax declarator:
                        return IsConstDeclaration(declarator);
                }
            }

            return false;
        }

        private static bool IsNameOf(InvocationExpressionSyntax invocation)
        {
            switch (invocation.Expression)
            {
                case IdentifierNameSyntax identifier:
                    return string.Equals(identifier.Identifier.ValueText, "nameof", StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        private static bool IsConstDeclaration(VariableDeclaratorSyntax declarator)
        {
            VariableDeclarationSyntax? declaration = declarator.Parent as VariableDeclarationSyntax;
            if (declaration == null)
            {
                return false;
            }

            SyntaxNode? holder = declaration.Parent;
            switch (holder)
            {
                case LocalDeclarationStatementSyntax local:
                    return HasConstModifier(local.Modifiers);
                case FieldDeclarationSyntax field:
                    return HasConstModifier(field.Modifiers);
                default:
                    return false;
            }
        }

        private static bool HasConstModifier(SyntaxTokenList modifiers)
        {
            return modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));
        }

        private static void Report(SymbolAnalysisContext context, List<Occurrence> occurrences)
        {
            Dictionary<string, List<Occurrence>> groups = new Dictionary<string, List<Occurrence>>(StringComparer.Ordinal);
            foreach (Occurrence occurrence in occurrences)
            {
                if (!groups.TryGetValue(occurrence.Value, out List<Occurrence>? group))
                {
                    group = new List<Occurrence>();
                    groups.Add(occurrence.Value, group);
                }

                group.Add(occurrence);
            }

            foreach (List<Occurrence> group in groups.Values)
            {
                group.Sort(Compare);
                Occurrence first = group[0];
                if (group.Count < first.MinOccurrences)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(Rule, first.Location, Truncate(first.Value), group.Count));
            }
        }

        private static int Compare(Occurrence left, Occurrence right)
        {
            int path = string.CompareOrdinal(left.Tree.FilePath, right.Tree.FilePath);
            if (path != 0)
            {
                return path;
            }

            return left.SpanStart.CompareTo(right.SpanStart);
        }

        private static string Truncate(string value)
        {
            if (value.Length <= 40)
            {
                return value;
            }

            return value.Substring(0, 40) + "...";
        }

        private sealed class Occurrence
        {
            internal Occurrence(string value, Location location, SyntaxTree tree, int spanStart, int minOccurrences)
            {
                Value = value;
                Location = location;
                Tree = tree;
                SpanStart = spanStart;
                MinOccurrences = minOccurrences;
            }

            internal string Value { get; }

            internal Location Location { get; }

            internal SyntaxTree Tree { get; }

            internal int SpanStart { get; }

            internal int MinOccurrences { get; }
        }
    }
}
