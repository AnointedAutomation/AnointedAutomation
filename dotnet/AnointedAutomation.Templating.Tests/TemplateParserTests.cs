// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Templating;
using Xunit;

namespace AnointedAutomation.Templating.Tests
{
    /// <summary>
    /// Proves <see cref="TemplateParser.Parse(string, TemplateOptions)"/> builds a tree for text, variables and
    /// nested if/else blocks, keeps escaped delimiters as text, and reports every syntax error at the right line
    /// and column.
    /// </summary>
    public sealed class TemplateParserTests
    {
        /// <summary>
        /// A third nested block above the limit throws at the opening tag of the third block.
        /// </summary>
        [Fact]
        public void Parse_DepthAboveMax_Throws()
        {
            TemplateOptions options = new TemplateOptions(2, false, TemplateOutputMode.PlainText);

            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("{{#if a}}{{#if b}}{{#if c}}{{/if}}{{/if}}{{/if}}", options));

            Assert.Equal(1, exception.Line);
            Assert.Equal(19, exception.Column);
            Assert.Contains("'c'", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Nesting exactly at the limit parses and builds the nested if nodes.
        /// </summary>
        [Fact]
        public void Parse_DepthAtMaximum_ReturnsNestedBlocks()
        {
            TemplateOptions options = new TemplateOptions(2, false, TemplateOutputMode.PlainText);

            Template template = TemplateParser.Parse("{{#if a}}{{#if b}}x{{/if}}{{/if}}", options);

            IfNode outer = Assert.IsType<IfNode>(Assert.Single(template.RootNodes));
            IfNode inner = Assert.IsType<IfNode>(Assert.Single(outer.ThenNodes));
            Assert.Equal("a", outer.Path);
            Assert.Equal("b", inner.Path);
        }

        /// <summary>
        /// A repeated else tag in one block throws at the second else tag.
        /// </summary>
        [Fact]
        public void Parse_DuplicateElse_Throws()
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("{{#if a}}x{{else}}y{{else}}z{{/if}}", CreateOptions()));

            Assert.Equal(20, exception.Column);
        }

        /// <summary>
        /// An escaped delimiter becomes literal text and is never parsed as a tag.
        /// </summary>
        [Fact]
        public void Parse_EscapedDelimiters_ProducesLiteralText()
        {
            Template template = TemplateParser.Parse("\\{{name}} and \\\\ end", CreateOptions());

            TextNode text = Assert.IsType<TextNode>(Assert.Single(template.RootNodes));
            Assert.Equal("{{name}} and \\ end", text.Text);
        }

        /// <summary>
        /// A hash directive that is not #if throws a syntax error that names the bad tag.
        /// </summary>
        [Theory]
        [InlineData("{{#iff a}}")]
        [InlineData("{{#if}}")]
        [InlineData("{{#if a b}}")]
        [InlineData("{{#unless a}}")]
        public void Parse_InvalidDirective_Throws(string source)
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse(source, CreateOptions()));

            Assert.Equal(1, exception.Line);
            Assert.Equal(1, exception.Column);
        }

        /// <summary>
        /// A path that is empty, starts with a digit or hyphen, or has an empty segment throws at the tag.
        /// </summary>
        [Theory]
        [InlineData("{{}}")]
        [InlineData("{{a b}}")]
        [InlineData("{{1a}}")]
        [InlineData("{{a-b}}")]
        [InlineData("{{a..b}}")]
        [InlineData("{{a.}}")]
        [InlineData("{{.a}}")]
        public void Parse_InvalidPath_Throws(string source)
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("ab" + source, CreateOptions()));

            Assert.Equal(1, exception.Line);
            Assert.Equal(3, exception.Column);
        }

        /// <summary>
        /// An if/else block builds an IfNode with the then and else nodes split by the else tag.
        /// </summary>
        [Fact]
        public void Parse_NestedIfElse_BuildsTree()
        {
            Template template = TemplateParser.Parse("{{#if user.active}}x{{else}}y{{/if}}", CreateOptions());

            IfNode node = Assert.IsType<IfNode>(Assert.Single(template.RootNodes));
            Assert.Equal("user.active", node.Path);
            Assert.Equal(2, node.Segments.Count);
            Assert.Equal("user", node.Segments[0]);
            Assert.Equal("active", node.Segments[1]);
            Assert.True(node.InElse);
            TextNode thenText = Assert.IsType<TextNode>(Assert.Single(node.ThenNodes));
            TextNode elseText = Assert.IsType<TextNode>(Assert.Single(node.ElseNodes));
            Assert.Equal("x", thenText.Text);
            Assert.Equal("y", elseText.Text);
        }

        /// <summary>
        /// A null options argument throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Parse_NullOptions_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => TemplateParser.Parse("text", null!));

            Assert.Equal("options", exception.ParamName);
        }

        /// <summary>
        /// A null source argument throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Parse_NullSource_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => TemplateParser.Parse(null!, CreateOptions()));

            Assert.Equal("source", exception.ParamName);
        }

        /// <summary>
        /// An else tag without an open if block throws at the else tag.
        /// </summary>
        [Fact]
        public void Parse_StrayElse_Throws()
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("ab{{else}}", CreateOptions()));

            Assert.Equal(1, exception.Line);
            Assert.Equal(3, exception.Column);
        }

        /// <summary>
        /// An end-if tag without an open if block throws at its own line and column.
        /// </summary>
        [Fact]
        public void Parse_StrayEndIf_Throws()
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("a\n{{/if}}", CreateOptions()));

            Assert.Equal(2, exception.Line);
            Assert.Equal(1, exception.Column);
        }

        /// <summary>
        /// An if block with no end-if reports the opening tag's line and column.
        /// </summary>
        [Fact]
        public void Parse_UnmatchedIf_ThrowsAtOpenTag()
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("line\n  {{#if a}}text", CreateOptions()));

            Assert.Equal(2, exception.Line);
            Assert.Equal(3, exception.Column);
            Assert.Contains("{{/if}}", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// A tag with no closing braces reports the line and column of the opening braces.
        /// </summary>
        [Fact]
        public void Parse_Unterminated_Throws()
        {
            TemplateSyntaxException exception = Assert.Throws<TemplateSyntaxException>(
                () => TemplateParser.Parse("xy\n  {{ a", CreateOptions()));

            Assert.Equal(2, exception.Line);
            Assert.Equal(3, exception.Column);
        }

        /// <summary>
        /// A source with text, a spaced variable tag and a dotted path parses into text and variable nodes in order.
        /// </summary>
        [Fact]
        public void Parse_ValidVariables_WithWhitespace()
        {
            Template template = TemplateParser.Parse("Hello {{ user.name }}!", CreateOptions());

            Assert.Equal(3, template.RootNodes.Count);
            TextNode greeting = Assert.IsType<TextNode>(template.RootNodes[0]);
            VariableNode variable = Assert.IsType<VariableNode>(template.RootNodes[1]);
            TextNode suffix = Assert.IsType<TextNode>(template.RootNodes[2]);
            Assert.Equal("Hello ", greeting.Text);
            Assert.Equal("user.name", variable.Path);
            Assert.Equal(2, variable.Segments.Count);
            Assert.Equal("user", variable.Segments[0]);
            Assert.Equal("name", variable.Segments[1]);
            Assert.Equal(7, variable.Column);
            Assert.Equal("!", suffix.Text);
        }

        /// <summary>
        /// A fresh options object for parsing tests.
        /// </summary>
        /// <returns>The options used by the parsing tests.</returns>
        private static TemplateOptions CreateOptions()
        {
            return new TemplateOptions(4, true, TemplateOutputMode.PlainText);
        }
    }
}
