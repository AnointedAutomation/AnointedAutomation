// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.IsPatternComparisonCodeFixProvider;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0003 code fix turns a single constant pattern into a comparison, keeps the surrounding
    /// expression valid, and stays away when the rewrite would change behaviour.
    /// </summary>
    public class IsPatternComparisonCodeFixTests
    {
        /// <summary>
        /// Proves <c>is null</c> becomes <c>== null</c>.
        /// </summary>
        [Fact]
        public async Task IsNull_FixesToEqualsNull()
        {
            string source = @"class C
{
    bool M(object value)
    {
        return value {|AA0003:is|} null;
    }
}";

            string fixedSource = @"class C
{
    bool M(object value)
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves <c>is not null</c> becomes <c>!= null</c>.
        /// </summary>
        [Fact]
        public async Task IsNotNull_FixesToNotEqualsNull()
        {
            string source = @"class C
{
    bool M(object value)
    {
        return value {|AA0003:is|} not null;
    }
}";

            string fixedSource = @"class C
{
    bool M(object value)
    {
        return value != null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a nullable value type keeps working: <c>int?</c> compares to <c>null</c> with <c>==</c>, and the
        /// nullable operator is the same check the pattern performs.
        /// </summary>
        [Fact]
        public async Task NullableInt_IsNull_Fixes()
        {
            string source = @"class C
{
    bool M(int? value)
    {
        return value {|AA0003:is|} null;
    }
}";

            string fixedSource = @"class C
{
    bool M(int? value)
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a numeric constant becomes an equality check.
        /// </summary>
        [Fact]
        public async Task IsFive_Fixes()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} 5;
    }
}";

            string fixedSource = @"class C
{
    bool M(int value)
    {
        return value == 5;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the negated numeric form becomes an inequality check.
        /// </summary>
        [Fact]
        public async Task IsNotFive_Fixes()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} not 5;
    }
}";

            string fixedSource = @"class C
{
    bool M(int value)
    {
        return value != 5;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the rewrite composes inside an <c>&amp;&amp;</c> chain without new parentheses.
        /// </summary>
        [Fact]
        public async Task InsideAndChain_Fixes()
        {
            string source = @"class C
{
    bool M(object value, int number)
    {
        return value {|AA0003:is|} null && number {|AA0003:is|} 1;
    }
}";

            string fixedSource = @"class C
{
    bool M(object value, int number)
    {
        return value == null && number == 1;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the fix parenthesizes the comparison where its new precedence needs it: the pattern in
        /// <c>flag == value is null</c> is the right operand of <c>==</c>, so the rewrite keeps that grouping.
        /// </summary>
        [Fact]
        public async Task BeforeEqualsChain_Parenthesizes()
        {
            string source = @"class C
{
    bool M(object value, bool flag)
    {
        return flag == value {|AA0003:is|} null;
    }
}";

            string fixedSource = @"class C
{
    bool M(object value, bool flag)
    {
        return flag == (value == null);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a string constant gets no fix: <c>==</c> on a string is a method call, and AA0002 governs it, so
        /// the developer picks the <c>string.Equals</c> comparison by hand.
        /// </summary>
        [Fact]
        public async Task String_NoFixOffered()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is ""a"";
    }
}";

            await AssertNoFixOfferedAsync(source);
        }

        /// <summary>
        /// Proves a type with a user-defined <c>operator ==</c> gets no fix: the operator would run instead of the
        /// pattern's reference check.
        /// </summary>
        [Fact]
        public async Task UserOperatorEquals_NoFixOffered()
        {
            string source = @"class Money
{
    public static implicit operator Money(int value)
    {
        return new Money();
    }

    public static bool operator ==(Money left, Money right)
    {
        return true;
    }

    public static bool operator !=(Money left, Money right)
    {
        return false;
    }

    public override bool Equals(object obj)
    {
        return false;
    }

    public override int GetHashCode()
    {
        return 0;
    }
}

class C
{
    bool M(Money money)
    {
        return money is 5;
    }
}";

            await AssertNoFixOfferedAsync(source);
        }

        /// <summary>
        /// Proves a combined <c>or</c> pattern gets no fix: there is no single comparison to write.
        /// </summary>
        [Fact]
        public async Task OrPattern_NoFixOffered()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value is 1 or 2;
    }
}";

            await AssertNoFixOfferedAsync(source);
        }

        /// <summary>
        /// Proves the batch fixer rewrites all four single-constant patterns in one pass (the harness applies the
        /// FixAll provider and compares it with the expected source).
        /// </summary>
        [Fact]
        public async Task FixAll_FourPatterns_AllFixed()
        {
            string source = @"class C
{
    bool M(object value, int number)
    {
        bool a = value {|AA0003:is|} null;
        bool b = value {|AA0003:is|} not null;
        bool c = number {|AA0003:is|} 5;
        bool d = number {|AA0003:is|} not 7;
        return a || b || c || d;
    }
}";

            string fixedSource = @"class C
{
    bool M(object value, int number)
    {
        bool a = value == null;
        bool b = value != null;
        bool c = number == 5;
        bool d = number != 7;
        return a || b || c || d;
    }
}";

            await AnalyzerTest.VerifyFixAllAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        private static async Task AssertNoFixOfferedAsync(string source)
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Project project = workspace.AddProject("Test", LanguageNames.CSharp)
                .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
            workspace.TryApplyChanges(project.Solution);

            Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
            SyntaxNode root = (await document.GetSyntaxRootAsync())!;
            IsPatternExpressionSyntax isPattern = root.DescendantNodes().OfType<IsPatternExpressionSyntax>().First();

            Diagnostic diagnostic = Diagnostic.Create(
                new DiagnosticDescriptor(
                    "AA0003",
                    "Use == or != instead of an is comparison",
                    "Use == or != instead of an is comparison",
                    "Test",
                    DiagnosticSeverity.Warning,
                    isEnabledByDefault: true),
                isPattern.IsKeyword.GetLocation());

            List<CodeAction> actions = new List<CodeAction>();
            CodeFixProvider provider = new CodeFix();
            await provider.RegisterCodeFixesAsync(
                new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None));

            Assert.Empty(actions);
        }
    }
}
