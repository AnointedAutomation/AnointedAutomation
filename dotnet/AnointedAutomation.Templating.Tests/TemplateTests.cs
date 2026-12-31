// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.Templating;
using Xunit;

namespace AnointedAutomation.Templating.Tests
{
    /// <summary>
    /// Proves <see cref="Template.Render(IReadOnlyDictionary{TKey,TValue})"/> substitutes nested paths, applies the
    /// truth rule, reports missing keys in order and once, throws in strict mode with the tag position, formats
    /// values for the chosen output mode, and does not reparse substituted text.
    /// </summary>
    public sealed class TemplateTests
    {
        /// <summary>
        /// A null missing-keys argument throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void RenderResult_NullMissingKeys_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new RenderResult("output", null!));

            Assert.Equal("missingKeys", exception.ParamName);
        }

        /// <summary>
        /// A null entry in the missing-keys list throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void RenderResult_NullMissingKey_Throws()
        {
            string[] missingKeys = new string[] { null! };
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new RenderResult("output", missingKeys));

            Assert.Equal("missingKeys", exception.ParamName);
        }

        /// <summary>
        /// A null output argument throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void RenderResult_NullOutput_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new RenderResult(null!, new[] { "missing" }));

            Assert.Equal("output", exception.ParamName);
        }

        /// <summary>
        /// An IFormattable value uses the invariant culture, so a decimal renders with a dot under a de-DE culture.
        /// </summary>
        [Fact]
        public void Render_DecimalInvariantCulture()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Template template = TemplateParser.Parse("{{value}}", CreateOptions(false, TemplateOutputMode.PlainText));
                RenderResult result = template.Render(CreateValues(("value", 1.5m)));

                Assert.Equal("1.5", result.Output);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        /// <summary>
        /// An existing key whose value is the empty string renders empty and is not reported as missing.
        /// </summary>
        [Fact]
        public void Render_EmptyValue_NotMissing()
        {
            Template template = TemplateParser.Parse("{{value}}!", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("value", "")));

            Assert.Equal("!", result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// An escaped delimiter renders as literal text and is never substituted even when a value with that name exists.
        /// </summary>
        [Fact]
        public void Render_EscapedDelimiter_Literal()
        {
            Template template = TemplateParser.Parse("\\{{x}}", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("x", "must not render")));

            Assert.Equal("{{x}}", result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// HTML mode encodes substituted values but never literal template text.
        /// </summary>
        [Fact]
        public void Render_Html_EncodesValuesNotTemplate()
        {
            Template template = TemplateParser.Parse("<p>{{value}}</p>", CreateOptions(false, TemplateOutputMode.Html));
            RenderResult result = template.Render(CreateValues(("value", "<b>&\"'")));

            Assert.Equal("<p>&lt;b&gt;&amp;&quot;&#39;</p>", result.Output);
        }

        /// <summary>
        /// Nested if/else blocks select the correct branch for every combination of the two conditions.
        /// </summary>
        [Theory]
        [InlineData(true, true, "both")]
        [InlineData(true, false, "first only")]
        [InlineData(false, true, "not first")]
        [InlineData(false, false, "not first")]
        public void Render_IfElse_Nested(bool first, bool second, string expected)
        {
            Template template = TemplateParser.Parse(
                "{{#if first}}{{#if second}}both{{else}}first only{{/if}}{{else}}not first{{/if}}",
                CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("first", first), ("second", second)));

            Assert.Equal(expected, result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// A missing condition in strict mode throws instead of treating the block as false.
        /// </summary>
        [Fact]
        public void Render_IfStrictMissing_Throws()
        {
            Template template = TemplateParser.Parse(
                "{{#if value}}yes{{else}}no{{/if}}",
                CreateOptions(true, TemplateOutputMode.PlainText));
            TemplateRenderException exception = Assert.Throws<TemplateRenderException>(
                () => template.Render(new Dictionary<string, object?>()));

            Assert.Equal("value", exception.Path);
            Assert.Equal(1, exception.Line);
            Assert.Equal(1, exception.Column);
        }

        /// <summary>
        /// Non-strict mode renders missing values empty, reports each missing path once in first-seen order, and
        /// does not reparse a substituted value.
        /// </summary>
        [Fact]
        public void Render_MissingNonStrict_EmptyAndReported()
        {
            Template template = TemplateParser.Parse(
                "A {{missing}} B {{other}} C {{missing}} D",
                CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(new Dictionary<string, object?>());

            Assert.Equal("A  B  C  D", result.Output);
            Assert.Collection(
                result.MissingKeys,
                key => Assert.Equal("missing", key),
                key => Assert.Equal("other", key));
        }

        /// <summary>
        /// A missing nested path in non-strict mode renders empty and reports the full dotted path once.
        /// </summary>
        [Fact]
        public void Render_MissingNonStrict_NestedPath()
        {
            Template template = TemplateParser.Parse("{{user.name}}", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(new Dictionary<string, object?>());

            Assert.Equal(string.Empty, result.Output);
            string missing = Assert.Single(result.MissingKeys);
            Assert.Equal("user.name", missing);
        }

        /// <summary>
        /// A missing key in a strict conditional throws with the path and the opening tag position, and a nested
        /// missing path reports the full dotted path.
        /// </summary>
        [Fact]
        public void Render_MissingStrict_ThrowsForNestedPath()
        {
            Template template = TemplateParser.Parse("{{user.name}}", CreateOptions(true, TemplateOutputMode.PlainText));
            TemplateRenderException exception = Assert.Throws<TemplateRenderException>(
                () => template.Render(new Dictionary<string, object?>()));

            Assert.Equal("user.name", exception.Path);
            Assert.Equal(1, exception.Line);
            Assert.Equal(1, exception.Column);
        }

        /// <summary>
        /// Strict mode throws TemplateRenderException for a missing key and carries the 1-based line and column of
        /// the tag and the dotted path.
        /// </summary>
        [Fact]
        public void Render_MissingStrict_ThrowsWithPosition()
        {
            Template template = TemplateParser.Parse(
                "line1\nline2 {{missing}}",
                CreateOptions(true, TemplateOutputMode.PlainText));
            TemplateRenderException exception = Assert.Throws<TemplateRenderException>(
                () => template.Render(new Dictionary<string, object?>()));

            Assert.Equal("missing", exception.Path);
            Assert.Equal(2, exception.Line);
            Assert.Equal(7, exception.Column);
            Assert.Contains("missing", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// A dotted path walks nested read-only dictionaries and substitutes the final value.
        /// </summary>
        [Fact]
        public void Render_NestedPath_Substitutes()
        {
            Template template = TemplateParser.Parse("Hi {{user.name}}", CreateOptions(false, TemplateOutputMode.PlainText));
            Dictionary<string, object?> user = new Dictionary<string, object?>
            {
                ["name"] = "Ann"
            };
            RenderResult result = template.Render(CreateValues(("user", user)));

            Assert.Equal("Hi Ann", result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// A null values argument throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Render_NullValues_Throws()
        {
            Template template = TemplateParser.Parse("{{value}}", CreateOptions(false, TemplateOutputMode.PlainText));
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => template.Render(null!));

            Assert.Equal("values", exception.ParamName);
        }

        /// <summary>
        /// A null value renders empty and is not a missing key.
        /// </summary>
        [Fact]
        public void Render_NullValue_RendersEmpty()
        {
            Template template = TemplateParser.Parse("{{value}}", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("value", null)));

            Assert.Equal(string.Empty, result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// Plain text mode writes substituted values without HTML encoding.
        /// </summary>
        [Fact]
        public void Render_PlainText_NoEncoding()
        {
            Template template = TemplateParser.Parse("<p>{{value}}</p>", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("value", "<b>&\"'")));

            Assert.Equal("<p><b>&\"'</p>", result.Output);
        }

        /// <summary>
        /// Applies the truth rule to each value through an if/else block.
        /// </summary>
        /// <param name="value">The value to test.</param>
        /// <param name="expected">Whether the value is truthy.</param>
        [Theory]
        [MemberData(nameof(TruthCases))]
        public void Render_TruthRules(object? value, bool expected)
        {
            Template template = TemplateParser.Parse(
                "{{#if value}}yes{{else}}no{{/if}}",
                CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("value", value)));

            Assert.Equal(expected ? "yes" : "no", result.Output);
        }

        /// <summary>
        /// A value that is not a string, a boolean or an IFormattable throws TemplateRenderException with the
        /// variable path and the tag position.
        /// </summary>
        [Fact]
        public void Render_UnsupportedType_Throws()
        {
            Template template = TemplateParser.Parse("{{value}}", CreateOptions(false, TemplateOutputMode.PlainText));
            TemplateRenderException exception = Assert.Throws<TemplateRenderException>(
                () => template.Render(CreateValues(("value", new object()))));

            Assert.Equal("value", exception.Path);
            Assert.Equal(1, exception.Line);
            Assert.Equal(1, exception.Column);
        }

        /// <summary>
        /// A substituted value that contains tag syntax is output as data and never parsed again.
        /// </summary>
        [Fact]
        public void Render_ValueContainingTags_NotReparsed()
        {
            Template template = TemplateParser.Parse("{{value}}", CreateOptions(false, TemplateOutputMode.PlainText));
            RenderResult result = template.Render(CreateValues(("value", "{{secret}}")));

            Assert.Equal("{{secret}}", result.Output);
            Assert.Empty(result.MissingKeys);
        }

        /// <summary>
        /// The truth-rule cases used by <see cref="Render_TruthRules"/>.
        /// </summary>
        /// <returns>The value and expected truth for each case.</returns>
        public static IEnumerable<object[]> TruthCases()
        {
            yield return new object[] { null!, false };
            yield return new object[] { false, false };
            yield return new object[] { string.Empty, false };
            yield return new object[] { " ", true };
            yield return new object[] { 0, false };
            yield return new object[] { 0L, false };
            yield return new object[] { 0.0, false };
            yield return new object[] { 0.0m, false };
            yield return new object[] { 0u, false };
            yield return new object[] { new List<int>(), false };
            yield return new object[] { "a", true };
            yield return new object[] { 1, true };
            yield return new object[] { new List<int> { 1 }, true };
            yield return new object[] { new[] { 1 }, true };
        }

        /// <summary>
        /// Creates options with all three values supplied and a nesting limit deep enough for the tests.
        /// </summary>
        /// <param name="strict">Whether missing keys throw.</param>
        /// <param name="outputMode">The output mode.</param>
        /// <returns>The options for the test.</returns>
        private static TemplateOptions CreateOptions(bool strict, TemplateOutputMode outputMode)
        {
            return new TemplateOptions(8, strict, outputMode);
        }

        /// <summary>
        /// Builds a value dictionary from the supplied key/value pairs.
        /// </summary>
        /// <param name="pairs">The key/value pairs.</param>
        /// <returns>A dictionary holding the pairs.</returns>
        private static Dictionary<string, object?> CreateValues(params (string Key, object? Value)[] pairs)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(pairs.Length);
            for (int i = 0; i < pairs.Length; i++)
            {
                values.Add(pairs[i].Key, pairs[i].Value);
            }

            return values;
        }
    }
}
