// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text;
using AnointedAutomation.A11yAudit.Html;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers root adoption of top-level content: with a head and a body synthesized, every head-only element goes to
    /// the head and every other element goes to the body, each in source order even when the page has many of them.
    /// </summary>
    public class HtmlAdoptionTests
    {
        /// <summary>
        /// Proves a page with hundreds of top-level elements keeps the source order in both the head and the body, and
        /// leaves the root with exactly the head then the body.
        /// </summary>
        [Fact]
        public void SynthesizedHeadAndBody_AdoptManyTopLevelElementsInSourceOrder()
        {
            const int count = 400;
            StringBuilder html = new StringBuilder();
            List<string> headTags = new List<string>();
            List<string> bodyTags = new List<string>();
            for (int i = 0; i < count; i++)
            {
                html.Append("<meta name=\"m").Append(i).Append("\">");
                headTags.Add("m" + i);
                html.Append("<div id=\"d").Append(i).Append("\"></div>");
                bodyTags.Add("d" + i);
            }

            HtmlDocument document = HtmlDocument.Parse(html.ToString());

            HtmlElement root = document.Root;
            Assert.Equal(2, root.Children.Count);
            HtmlElement head = root.Children[0];
            HtmlElement body = root.Children[1];
            Assert.Equal("head", head.TagName);
            Assert.Equal("body", body.TagName);
            Assert.Equal(count, head.Children.Count);
            Assert.Equal(count, body.Children.Count);
            for (int i = 0; i < count; i++)
            {
                Assert.Equal(headTags[i], head.Children[i].GetAttribute("name"));
                Assert.Equal(bodyTags[i], body.Children[i].GetAttribute("id"));
                Assert.Same(head, head.Children[i].Parent);
                Assert.Same(body, body.Children[i].Parent);
            }
        }
    }
}
