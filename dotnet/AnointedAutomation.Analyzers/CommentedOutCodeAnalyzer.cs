// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0026: report a block of consecutive single-line comments, or a block comment, whose text parses as C# code.
    /// It replaces the SonarAnalyzer S125 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CommentedOutCodeAnalyzer : DiagnosticAnalyzer
    {
        private static readonly char[] CodeMarkers = { ';', '{', '}', '=' };

        private static readonly CSharpParseOptions ParseOptions = new CSharpParseOptions(LanguageVersion.Latest);

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0026.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule26,
            title: "Remove commented-out code",
            messageFormat: "Remove this commented-out code. Git keeps the history.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Commented-out code becomes stale and hides the code that is still live. Delete it; git keeps the history.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptor this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the syntax tree action that scans the comments of each file.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxTreeAction(Analyze);
        }

        private static void Analyze(SyntaxTreeAnalysisContext context)
        {
            SyntaxTree tree = context.Tree;
            if (GeneratedCode.IsGenerated(tree))
            {
                return;
            }

            SyntaxNode root = tree.GetRoot(context.CancellationToken);
            SourceText source = tree.GetText(context.CancellationToken);
            List<SyntaxTrivia> comments = root.DescendantTrivia()
                .Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                .ToList();

            int index = 0;
            while (index < comments.Count)
            {
                SyntaxTrivia first = comments[index];
                if (first.IsKind(SyntaxKind.MultiLineCommentTrivia))
                {
                    AnalyzeBlockComment(context, first);
                    index++;
                }
                else
                {
                    index = AnalyzeSingleLineBlock(context, comments, index, source);
                }
            }
        }

        private static void AnalyzeBlockComment(SyntaxTreeAnalysisContext context, SyntaxTrivia first)
        {
            string raw = first.ToString();
            if (!raw.StartsWith("/**", StringComparison.Ordinal))
            {
                ReportIfCode(context, first, StripBlockComment(raw));
            }
        }

        private static int AnalyzeSingleLineBlock(
            SyntaxTreeAnalysisContext context,
            List<SyntaxTrivia> comments,
            int index,
            SourceText source)
        {
            SyntaxTrivia first = comments[index];
            string raw = first.ToString();
            if (raw.StartsWith("///", StringComparison.Ordinal))
            {
                return index + 1;
            }

            StringBuilder builder = new StringBuilder(StripSingleLineComment(raw));
            SyntaxTrivia previous = first;
            int next = index + 1;
            while (next < comments.Count && IsConsecutiveComment(source, previous, comments[next]))
            {
                SyntaxTrivia candidate = comments[next];
                builder.Append('\n');
                builder.Append(StripSingleLineComment(candidate.ToString()));
                previous = candidate;
                next++;
            }

            ReportIfCode(context, first, builder.ToString());
            return next;
        }

        private static bool IsConsecutiveComment(SourceText source, SyntaxTrivia previous, SyntaxTrivia candidate)
        {
            if (!candidate.IsKind(SyntaxKind.SingleLineCommentTrivia)
                || candidate.ToString().StartsWith("///", StringComparison.Ordinal))
            {
                return false;
            }

            return AreAdjacentLines(source, previous, candidate);
        }

        private static bool AreAdjacentLines(SourceText source, SyntaxTrivia previous, SyntaxTrivia next)
        {
            LinePosition previousEnd = previous.GetLocation().GetLineSpan().EndLinePosition;
            LinePosition nextStart = next.GetLocation().GetLineSpan().StartLinePosition;
            if (nextStart.Line != previousEnd.Line + 1)
            {
                return false;
            }

            string gap = source.ToString(TextSpan.FromBounds(previous.Span.End, next.Span.Start));
            return gap.All(char.IsWhiteSpace);
        }

        private static string StripSingleLineComment(string raw)
        {
            return raw.Substring(2);
        }

        private static string StripBlockComment(string raw)
        {
            string inner = raw.Substring(2);
            if (inner.EndsWith("*/", StringComparison.Ordinal))
            {
                inner = inner.Substring(0, inner.Length - 2);
            }

            return inner;
        }

        private static void ReportIfCode(SyntaxTreeAnalysisContext context, SyntaxTrivia first, string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return;
            }

            if (trimmed.StartsWith("TODO", StringComparison.Ordinal)
                || trimmed.StartsWith("NOTE", StringComparison.Ordinal)
                || trimmed.StartsWith("Copyright", StringComparison.Ordinal))
            {
                return;
            }

            if (trimmed.IndexOfAny(CodeMarkers) < 0)
            {
                return;
            }

            if (!IsCode(text))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, first.GetLocation()));
        }

        private static bool IsCode(string text)
        {
            return ParsesAsStatements(text) || ParsesAsMembers(text);
        }

        private static bool ParsesAsStatements(string text)
        {
            string source = "class __C { void __M() {\n" + text + "\n} }";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, ParseOptions);
            if (tree.GetDiagnostics().Any())
            {
                return false;
            }

            SyntaxNode root = tree.GetRoot();
            MethodDeclarationSyntax? method = root.DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(candidate => string.Equals(candidate.Identifier.ValueText, "__M", StringComparison.Ordinal));
            return method != null && method.Body != null && method.Body.Statements.Count > 0;
        }

        private static bool ParsesAsMembers(string text)
        {
            string source = "class __C {\n" + text + "\n}";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, ParseOptions);
            if (tree.GetDiagnostics().Any())
            {
                return false;
            }

            CompilationUnitSyntax? root = tree.GetRoot() as CompilationUnitSyntax;
            if (root == null)
            {
                return false;
            }

            ClassDeclarationSyntax? type = root.Members
                .OfType<ClassDeclarationSyntax>()
                .FirstOrDefault(member => string.Equals(member.Identifier.ValueText, "__C", StringComparison.Ordinal));
            return type != null && type.Members.Count > 0;
        }
    }
}
