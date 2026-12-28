// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.Text;
using AnointedAutomation.A11yAudit.Html;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Runs the HTML parser tests alone so the timing test is not skewed by parallel work.
    /// </summary>
    [CollectionDefinition("HtmlParser", DisableParallelization = true)]
    public sealed class HtmlParserCollection
    {
    }

    /// <summary>
    /// Covers #849: the dependency-free HTML parser. Every test proves one rule of the supported subset the package
    /// README lists, so a rule issue can rely on the tree it reads.
    /// </summary>
    [Collection("HtmlParser")]
    public class HtmlParserTests
    {

        /// <summary>Proves double-quoted, single-quoted and unquoted attribute values all read, and a valueless attribute is empty.</summary>
        [Fact]
        public void Parse_AttributeQuotingStyles_AllRead()
        {
            HtmlDocument document = HtmlDocument.Parse("<a href=\"1\" title='2' data-x=3 hidden>");

            HtmlElement anchor = First(document, "a");

            Assert.Equal("1", anchor.GetAttribute("href"));
            Assert.Equal("2", anchor.GetAttribute("title"));
            Assert.Equal("3", anchor.GetAttribute("data-x"));
            Assert.Equal(string.Empty, anchor.GetAttribute("hidden"));
            Assert.True(anchor.HasAttribute("hidden"));
        }

        /// <summary>Proves the five XML entities and the numeric references decode, while an unknown entity stays literal.</summary>
        [Fact]
        public void Parse_Entities_Decoded()
        {
            HtmlDocument document = HtmlDocument.Parse("<p>&amp;&lt;&#65;&#x42;&nbsp;&foo;</p>");

            Assert.Equal("&<AB\u00A0&foo;", First(document, "p").TextContent());
        }

        /// <summary>
        /// Proves the recorded position points into the source: the tag of <c>"\n &lt;b&gt;"</c> is on the second line, at
        /// the second character of that line, which is its <c>&lt;</c>.
        /// </summary>
        [Fact]
        public void Parse_LineAndColumn_Recorded()
        {
            HtmlDocument document = HtmlDocument.Parse("\n <b>");

            HtmlElement bold = First(document, "b");

            Assert.Equal(2, bold.line);
            Assert.Equal(2, bold.column);
        }
        /// <summary>
        /// Proves nested and unclosed tags build the tree a browser builds: a second paragraph closes the first, and an
        /// end tag closes every element opened after its match.
        /// </summary>
        [Fact]
        public void Parse_NestedAndUnclosedTags_BuildsExpectedTree()
        {
            HtmlDocument document = HtmlDocument.Parse("<div><p>a<p>b</div>");

            HtmlElement div = First(document, "div");

            Assert.Equal(2, div.Children.Count);
            Assert.Equal("p", div.Children[0].TagName);
            Assert.Equal("p", div.Children[1].TagName);
            Assert.Equal("a", div.Children[0].TextContent());
            Assert.Equal("b", div.Children[1].TextContent());
        }

        /// <summary>Proves the content of <c>noscript</c> is parsed as normal HTML, so an image inside it is audited.</summary>
        [Fact]
        public void Parse_Noscript_ContentParsed()
        {
            HtmlDocument document = HtmlDocument.Parse("<noscript><img src=\"x\"></noscript>");

            HtmlElement image = First(document, "img");

            HtmlElement? parent = image.Parent;
            Assert.False(parent == null, "The image has no parent.");
            Assert.Equal("noscript", parent.TagName);
        }

        /// <summary>Proves null input fails fast instead of returning an empty page that would hide a bug.</summary>
        [Fact]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => HtmlDocument.Parse(null!));
        }

        /// <summary>
        /// Proves parse time grows linearly with the number of top-level elements rather than quadratically: quadrupling
        /// 4,000 top-level divs to 16,000 stays near four times the time, while the old per-item removal grew near sixteen
        /// times. Both sizes are timed in the same run, each sample parses the page many times so timer noise is small,
        /// and the best paired ratio of several runs is taken, so a busy machine does not fail the test.
        /// </summary>
        [Fact]
        public void Parse_OneMegabyteInput_TimeGrowsLinearly()
        {
            const int smallCount = 4000;
            const int largeCount = 16000;
            const int runs = 7;
            const int iterations = 20;
            string small = TopLevelDivs(smallCount);
            string large = TopLevelDivs(largeCount);

            TimeParse(small, iterations);
            TimeParse(large, iterations);

            double bestRatio = double.MaxValue;
            for (int i = 0; i < runs; i++)
            {
                long smallTicks;
                long largeTicks;
                if (i % 2 == 0)
                {
                    smallTicks = TimeParse(small, iterations);
                    largeTicks = TimeParse(large, iterations);
                }
                else
                {
                    largeTicks = TimeParse(large, iterations);
                    smallTicks = TimeParse(small, iterations);
                }

                Assert.True(smallTicks > 0, "The small page parsed too fast to time.");
                double ratio = (double)largeTicks / smallTicks;
                if (ratio < bestRatio)
                {
                    bestRatio = ratio;
                }
            }

            Assert.True(
                bestRatio < 10.0,
                "Quadrupling the top-level elements took " + bestRatio.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    + " times as long; expected linear growth near 4.");
        }

        /// <summary>Proves script content and comments are skipped: the script keeps no children and neither reaches the page text.</summary>
        [Fact]
        public void Parse_ScriptAndComments_Skipped()
        {
            HtmlDocument document = HtmlDocument.Parse("<script>var hidden = 1;</script><!--secret--><p>shown</p>");

            HtmlElement script = First(document, "script");
            string pageText = document.Root.TextContent();

            Assert.Empty(script.Children);
            Assert.DoesNotContain("secret", pageText, StringComparison.Ordinal);
            Assert.DoesNotContain("var hidden", pageText, StringComparison.Ordinal);
            Assert.Equal("shown", First(document, "p").TextContent());
        }

        /// <summary>Proves an attribute name inside <c>svg</c> keeps its source case, so <c>viewBox</c> is readable.</summary>
        [Fact]
        public void Parse_Svg_KeepsViewBoxCase()
        {
            HtmlDocument document = HtmlDocument.Parse("<svg viewBox=\"0 0 10 10\"><circle cx=\"5\"></circle></svg>");

            Assert.Equal("0 0 10 10", First(document, "svg").GetAttribute("viewBox"));
        }

        /// <summary>Proves a template and its whole subtree are dropped, so a rule never audits content the page hides.</summary>
        [Fact]
        public void Parse_Template_Dropped()
        {
            HtmlDocument document = HtmlDocument.Parse("<template><img src=\"x\"></template><p>b</p>");

            Assert.DoesNotContain(document.AllElements, element => string.Equals(element.TagName, "img", StringComparison.Ordinal));
        }

        /// <summary>Proves a void element never takes children, so the following element goes to the parent.</summary>
        [Fact]
        public void Parse_VoidElements_TakeNoChildren()
        {
            HtmlDocument document = HtmlDocument.Parse("<img src=x><span>t</span>");

            HtmlElement image = First(document, "img");
            HtmlElement span = First(document, "span");

            Assert.Empty(image.Children);
            HtmlElement? parent = span.Parent;
            Assert.False(parent == null, "The span has no parent.");
            Assert.Equal("body", parent.TagName);
        }

        /// <summary>Finds the first element with a tag, for a readable assertion.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="tagName">The lower-case tag name.</param>
        /// <returns>The element.</returns>
        /// <exception cref="InvalidOperationException">No element has that tag.</exception>
        private static HtmlElement First(HtmlDocument document, string tagName)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, tagName, StringComparison.Ordinal))
                {
                    return document.AllElements[i];
                }
            }

            throw new InvalidOperationException("The page has no " + tagName + " element.");
        }

        /// <summary>Parses a page several times and returns the elapsed stopwatch ticks.</summary>
        /// <param name="html">The HTML source.</param>
        /// <param name="iterations">The number of parses to time together.</param>
        /// <returns>The elapsed ticks.</returns>
        private static long TimeParse(string html, int iterations)
        {
            Stopwatch watch = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++)
            {
                HtmlDocument document = HtmlDocument.Parse(html);
                Assert.NotNull(document.Root);
            }

            watch.Stop();
            return watch.ElapsedTicks;
        }

        /// <summary>Builds a page whose root has the given number of top-level divs.</summary>
        /// <param name="count">The number of top-level divs.</param>
        /// <returns>The HTML source.</returns>
        private static string TopLevelDivs(int count)
        {
            StringBuilder builder = new StringBuilder(count * 32);
            for (int i = 0; i < count; i++)
            {
                builder.Append("<div class=\"a\"><p>text</p></div>");
            }

            return builder.ToString();
        }
    }
}
