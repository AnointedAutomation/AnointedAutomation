// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Detects the source that makes a suite fail the determinism and no-skip checks: skipped tests and retry
    /// loops.
    /// </summary>
    internal static class SkipDetector
    {
        /// <summary>
        /// Proves a source fails the no-skip and determinism checks at all.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source skips a test or retries a loop.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsForbidden(string source)
        {
            return IsSkip(source) || IsRetryLoop(source);
        }

        /// <summary>
        /// Proves a source holds a retry loop: a retry attribute or a rerun of the whole body.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source retries a test.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsRetryLoop(string source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
            if (HasRetryAttribute(tree))
            {
                return true;
            }

            return HasRetryLoopInTestMethod(tree);
        }

        /// <summary>
        /// Proves a source holds a skip: a skipped fact or theory, an ignore, or a skip with a reason.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source skips a test.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsSkip(string source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (source.Contains("Skip.If", StringComparison.Ordinal))
            {
                return true;
            }

            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
            return tree.GetRoot().DescendantNodes().OfType<AttributeSyntax>().Any(IsSkipAttribute);
        }

        private static string GetAttributeName(AttributeSyntax attribute)
        {
            switch (attribute.Name)
            {
                case IdentifierNameSyntax identifier:
                    return identifier.Identifier.ValueText;
                case QualifiedNameSyntax qualified:
                    return qualified.Right.Identifier.ValueText;
                default:
                    return attribute.Name.ToString();
            }
        }

        private static bool HasRetryAttribute(SyntaxTree tree)
        {
            return tree.GetRoot().DescendantNodes().OfType<AttributeSyntax>().Any(attribute =>
            {
                string name = GetAttributeName(attribute);
                return name.IndexOf("Retry", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Repeat", StringComparison.Ordinal) >= 0;
            });
        }

        private static bool HasRetryLoopInTestMethod(SyntaxTree tree)
        {
            return tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Where(IsTestMethod)
                .Any(method => method.DescendantNodes().OfType<WhileStatementSyntax>()
                    .Any(whileStatement => IsTrueLiteral(whileStatement.Condition)));
        }

        private static bool IsSkipAttribute(AttributeSyntax attribute)
        {
            string name = GetAttributeName(attribute);
            if (name.IndexOf("Ignore", StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            AttributeArgumentListSyntax? argumentList = attribute.ArgumentList;
            if (argumentList == null)
            {
                return false;
            }

            return argumentList.Arguments.Any(argument =>
                argument.NameEquals != null &&
                string.Equals(argument.NameEquals.Name.Identifier.ValueText, "Skip", StringComparison.Ordinal));
        }

        private static bool IsTestMethod(MethodDeclarationSyntax method)
        {
            return method.AttributeLists.SelectMany(list => list.Attributes).Any(attribute =>
            {
                string name = GetAttributeName(attribute);
                return name.IndexOf("Test", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Fact", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Theory", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Retry", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Repeat", StringComparison.Ordinal) >= 0
                    || name.IndexOf("Case", StringComparison.Ordinal) >= 0;
            });
        }

        private static bool IsTrueLiteral(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case LiteralExpressionSyntax literal:
                    return literal.Token.IsKind(SyntaxKind.TrueKeyword);
                default:
                    return false;
            }
        }
    }
}
