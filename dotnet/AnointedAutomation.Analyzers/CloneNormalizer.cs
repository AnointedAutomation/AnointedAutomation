// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AnointedAutomation.Algorithms.Sequences;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Normalizes a syntax body for duplicate detection: local variables, lambda parameters and pattern variables
    /// become positional placeholders in first-use order, so copies that differ only in variable names compare equal.
    /// </summary>
    internal static class CloneNormalizer
    {
        /// <summary>The suffix added to a diagnostic message when a copy matched only after renaming.</summary>
        internal const string RenameSuffix = " (same logic, different variable names)";

        private const string VariablePrefix = "\u0001var:";
        private const string LiteralPrefix = "\u0001lit:";
        private const string ParameterPrefix = "$p";

        /// <summary>One normalized body: the renamed token sequence and the spelling-only sequence.</summary>
        internal sealed class NormalizedBody
        {
            internal NormalizedBody(IReadOnlyList<string> comparison, IReadOnlyList<string> spelling)
            {
                Comparison = comparison;
                Spelling = spelling;
            }

            /// <summary>Gets the token sequence with renamable names replaced by placeholders.</summary>
            internal IReadOnlyList<string> Comparison { get; }

            /// <summary>
            /// Gets the token sequence with original names and with literals normalized under the same option. Two
            /// spelling sequences differ only when the exact text (or a literal) differed, so a match needed renaming.
            /// </summary>
            internal IReadOnlyList<string> Spelling { get; }
        }

        /// <summary>
        /// Creates the positional placeholder map for a method's own parameters: parameter <c>i</c> maps to
        /// <c>$pi</c> in every body, so a swapped use of two parameters differs.
        /// </summary>
        /// <param name="method">The method whose parameters are mapped.</param>
        /// <returns>The placeholder per parameter symbol.</returns>
        internal static Dictionary<ISymbol, string> ParameterPlaceholders(IMethodSymbol method)
        {
            Dictionary<ISymbol, string> placeholders = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                placeholders[method.Parameters[i]] = ParameterPrefix + i.ToString(CultureInfo.InvariantCulture);
            }

            return placeholders;
        }

        /// <summary>Normalizes one syntax node.</summary>
        /// <param name="node">The node to normalize.</param>
        /// <param name="model">The semantic model used to resolve symbols and literal types.</param>
        /// <param name="ignoreLiterals">Whether literals of one type become one placeholder.</param>
        /// <param name="fixedParameters">Parameter placeholders by symbol, or null to rename parameters by first use.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The normalized body.</returns>
        internal static NormalizedBody Normalize(
            SyntaxNode node,
            SemanticModel model,
            bool ignoreLiterals,
            IReadOnlyDictionary<ISymbol, string>? fixedParameters,
            CancellationToken cancellationToken)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            return Normalize(new[] { node }, model, ignoreLiterals, fixedParameters, cancellationToken);
        }

        /// <summary>Normalizes several syntax nodes as one body, so a variable declared in one node keeps its placeholder in the next.</summary>
        /// <param name="nodes">The nodes to normalize, in order.</param>
        /// <param name="model">The semantic model used to resolve symbols and literal types.</param>
        /// <param name="ignoreLiterals">Whether literals of one type become one placeholder.</param>
        /// <param name="fixedParameters">Parameter placeholders by symbol, or null to rename parameters by first use.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The normalized body.</returns>
        internal static NormalizedBody Normalize(
            IReadOnlyList<SyntaxNode> nodes,
            SemanticModel model,
            bool ignoreLiterals,
            IReadOnlyDictionary<ISymbol, string>? fixedParameters,
            CancellationToken cancellationToken)
        {
            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            Builder builder = new Builder(nodes, model, ignoreLiterals, fixedParameters, cancellationToken);
            for (int n = 0; n < nodes.Count; n++)
            {
                SyntaxNode node = nodes[n];
                if (node == null)
                {
                    throw new ArgumentException("The node at index " + n.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(nodes));
                }

                foreach (SyntaxToken token in node.DescendantTokens())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    builder.Append(token);
                }
            }

            return builder.Build();
        }

        private sealed class Builder
        {
            private readonly CancellationToken cancellationToken;
            private readonly List<string> comparison = new List<string>();
            private readonly IReadOnlyDictionary<ISymbol, string>? fixedParameters;
            private readonly bool ignoreLiterals;
            private readonly SemanticModel model;
            private readonly IReadOnlyList<SyntaxNode> nodes;
            private readonly List<string> spelling = new List<string>();
            private readonly Dictionary<ISymbol, string> variableKeys = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);

            internal Builder(
                IReadOnlyList<SyntaxNode> nodes,
                SemanticModel model,
                bool ignoreLiterals,
                IReadOnlyDictionary<ISymbol, string>? fixedParameters,
                CancellationToken cancellationToken)
            {
                this.nodes = nodes;
                this.model = model;
                this.ignoreLiterals = ignoreLiterals;
                this.fixedParameters = fixedParameters;
                this.cancellationToken = cancellationToken;
            }

            internal void Append(SyntaxToken token)
            {
                if (ignoreLiterals && TryGetLiteralPlaceholder(token, out string? literal))
                {
                    comparison.Add(literal!);
                    spelling.Add(literal!);
                    return;
                }

                if (token.IsKind(SyntaxKind.IdentifierToken) && TryGetRenamableSymbol(token, out ISymbol? symbol))
                {
                    AddRenamable(token, symbol!);
                    return;
                }

                comparison.Add(token.Text);
                spelling.Add(token.Text);
            }

            internal NormalizedBody Build()
            {
                return new NormalizedBody(TokenSequence.AlphaNormalize(comparison, IsVariableKey), spelling);
            }

            private static bool IsVariableKey(string token)
            {
                return token.StartsWith(VariablePrefix, StringComparison.Ordinal);
            }

            private static bool TryGetLiteralPlaceholder(SyntaxToken token, out string? placeholder)
            {
                placeholder = null;
                if (!(token.Parent is LiteralExpressionSyntax literal) || literal.Token != token)
                {
                    return false;
                }

                ITypeSymbol? type = model.GetTypeInfo(literal, CancellationToken.None).Type;
                string typeName = type == null ? literal.Kind().ToString() : type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                placeholder = LiteralPrefix + typeName;
                return true;
            }

            private static bool TryGetRenamableSymbol(SyntaxToken token, out ISymbol? symbol)
            {
                symbol = GetSymbolForToken(token);
                return symbol is ILocalSymbol || symbol is IParameterSymbol;
            }

            private static ISymbol? GetSymbolForToken(SyntaxToken token)
            {
                SyntaxNode? parent = token.Parent;
                if (parent == null)
                {
                    return null;
                }

                if (parent is VariableDeclaratorSyntax || parent is ParameterSyntax || parent is SingleVariableDesignationSyntax)
                {
                    return GetDeclaredSymbol(token, parent);
                }

                if (parent is CatchDeclarationSyntax || parent is ForEachStatementSyntax)
                {
                    return GetDeclaredSymbol(token, parent);
                }

                if (parent is IdentifierNameSyntax name)
                {
                    return name.Parent is NameColonSyntax || IsInsideNameOf(name) ? null : model.GetSymbolInfo(name, CancellationToken.None).Symbol;
                }

                return null;
            }

            private static ISymbol? GetDeclaredSymbol(SyntaxToken token, SyntaxNode declaration)
            {
                if (declaration is VariableDeclaratorSyntax declarator && declarator.Identifier == token)
                {
                    return model.GetDeclaredSymbol(declarator, CancellationToken.None);
                }

                if (declaration is ParameterSyntax parameter && parameter.Identifier == token)
                {
                    return model.GetDeclaredSymbol(parameter, CancellationToken.None);
                }

                if (declaration is SingleVariableDesignationSyntax designation && designation.Identifier == token)
                {
                    return model.GetDeclaredSymbol(designation, CancellationToken.None);
                }

                if (declaration is CatchDeclarationSyntax catchDeclaration && catchDeclaration.Identifier == token)
                {
                    return model.GetDeclaredSymbol(catchDeclaration, CancellationToken.None);
                }

                if (declaration is ForEachStatementSyntax forEach && forEach.Identifier == token)
                {
                    return model.GetDeclaredSymbol(forEach, CancellationToken.None);
                }

                return null;
            }

            private static bool IsInsideNameOf(SyntaxNode node)
            {
                for (SyntaxNode? current = node.Parent; current != null; current = current.Parent)
                {
                    if (current is InvocationExpressionSyntax invocation
                        && invocation.Expression is IdentifierNameSyntax identifier
                        && string.Equals(identifier.Identifier.ValueText, "nameof", StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            private void AddRenamable(SyntaxToken token, ISymbol symbol)
            {
                spelling.Add(token.Text);
                if (fixedParameters != null && fixedParameters.TryGetValue(symbol, out string? fixedPlaceholder))
                {
                    comparison.Add(fixedPlaceholder);
                    return;
                }

                if (!IsDeclaredWithin(symbol))
                {
                    comparison.Add(token.Text);
                    return;
                }

                if (!variableKeys.TryGetValue(symbol, out string? key))
                {
                    key = VariablePrefix + variableKeys.Count.ToString(CultureInfo.InvariantCulture);
                    variableKeys.Add(symbol, key);
                }

                comparison.Add(key);
            }

            private bool IsDeclaredWithin(ISymbol symbol)
            {
                foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
                {
                    SyntaxNode declaration = reference.GetSyntax(cancellationToken);
                    for (int n = 0; n < nodes.Count; n++)
                    {
                        if (declaration.SyntaxTree == nodes[n].SyntaxTree && nodes[n].Span.Contains(declaration.Span))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }
    }
}
