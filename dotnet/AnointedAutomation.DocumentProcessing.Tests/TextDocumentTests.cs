// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DocumentProcessing.Tests
{
    /// <summary>
    /// Unit tests for TextDocument parsing: line numbering, line endings, blank lines and sections.
    /// </summary>
    public class TextDocumentTests
    {
        private const string Line1 = "Line 1";
        private const string Line2 = "Line 2";
        private const string Line3 = "Line 3";

        /// <summary>
        /// Proves that blank lines are included in Lines and split the content into sections.
        /// </summary>
        [Fact]
        public void Parse_BlankLines_SplitSections()
        {
            TextDocument doc = TextDocument.Parse("Line 1\n\nLine 3");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal("", doc.Lines[1].Text);
            Assert.Equal(2, doc.Sections.Count);
            Assert.Single(doc.Sections[0].Lines);
            Assert.Single(doc.Sections[1].Lines);
        }

        /// <summary>
        /// Proves that CRLF, LF and CR line endings in one text produce the same numbered lines without extra breaks.
        /// </summary>
        [Fact]
        public void Parse_CrLfLfCr_SameLines()
        {
            TextDocument doc = TextDocument.Parse("Line 1\r\nLine 2\nLine 3\rLine 4");

            Assert.Equal(4, doc.Lines.Count);
            Assert.Equal(Line1, doc.Lines[0].Text);
            Assert.Equal(Line2, doc.Lines[1].Text);
            Assert.Equal(Line3, doc.Lines[2].Text);
            Assert.Equal("Line 4", doc.Lines[3].Text);
            Assert.Equal(1, doc.Lines[0].LineNumber);
            Assert.Equal(2, doc.Lines[1].LineNumber);
            Assert.Equal(3, doc.Lines[2].LineNumber);
            Assert.Equal(4, doc.Lines[3].LineNumber);
        }

        /// <summary>
        /// Proves that CRLF line endings are handled and not duplicated.
        /// </summary>
        [Fact]
        public void Parse_CRLF_HandledOnce()
        {
            TextDocument doc = TextDocument.Parse("Line 1\r\nLine 2\r\nLine 3");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal(Line1, doc.Lines[0].Text);
            Assert.Equal(Line2, doc.Lines[1].Text);
            Assert.Equal(Line3, doc.Lines[2].Text);
        }

        /// <summary>
        /// Proves that CR-only line endings are handled.
        /// </summary>
        [Fact]
        public void Parse_CROnly_Handled()
        {
            TextDocument doc = TextDocument.Parse("Line 1\rLine 2\rLine 3");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal(Line1, doc.Lines[0].Text);
            Assert.Equal(Line2, doc.Lines[1].Text);
            Assert.Equal(Line3, doc.Lines[2].Text);
        }

        /// <summary>
        /// Proves that an empty string produces no lines and no sections.
        /// </summary>
        [Fact]
        public void Parse_Empty_NoLinesNoSections()
        {
            TextDocument doc = TextDocument.Parse("");

            Assert.Empty(doc.Lines);
            Assert.Empty(doc.Sections);
        }

        /// <summary>
        /// Proves that leading blank lines create no section.
        /// </summary>
        [Fact]
        public void Parse_LeadingBlanks_NoSection()
        {
            TextDocument doc = TextDocument.Parse("\n\nLine 1\nLine 2");

            Assert.Equal(4, doc.Lines.Count);
            Assert.Single(doc.Sections);
            Assert.Equal(2, doc.Sections[0].Lines.Count);
        }

        /// <summary>
        /// Proves that mixed line endings are all handled.
        /// </summary>
        [Fact]
        public void Parse_MixedEndings_AllHandled()
        {
            TextDocument doc = TextDocument.Parse("Line 1\nLine 2\r\nLine 3\rLine 4");

            Assert.Equal(4, doc.Lines.Count);
            Assert.Equal(Line1, doc.Lines[0].Text);
            Assert.Equal(Line2, doc.Lines[1].Text);
            Assert.Equal(Line3, doc.Lines[2].Text);
            Assert.Equal("Line 4", doc.Lines[3].Text);
        }

        /// <summary>
        /// Proves that multiple blank lines between content create one section break.
        /// </summary>
        [Fact]
        public void Parse_MultipleBlanks_OneBreak()
        {
            TextDocument doc = TextDocument.Parse("Line 1\n\n\nLine 4");

            Assert.Equal(4, doc.Lines.Count);
            Assert.Equal(2, doc.Sections.Count);
            Assert.Single(doc.Sections[0].Lines);
            Assert.Single(doc.Sections[1].Lines);
        }

        /// <summary>
        /// Proves that null encoding throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Parse_NullEncoding_Throws()
        {
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream())
            {
                Assert.Throws<ArgumentNullException>(() => TextDocument.Parse(stream, null!));
            }
        }

        /// <summary>
        /// Proves that null stream throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Parse_NullStream_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TextDocument.Parse((System.IO.Stream)null!, System.Text.Encoding.UTF8));
        }

        /// <summary>
        /// Proves that null input throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TextDocument.Parse((string)null!));
        }

        /// <summary>
        /// Proves that sections have 0-based index and their lines keep original line numbers.
        /// </summary>
        [Fact]
        public void Parse_Sections_HaveIndexAndOriginalLineNumbers()
        {
            TextDocument doc = TextDocument.Parse("A\nB\n\nC\nD");

            Assert.Equal(2, doc.Sections.Count);
            Assert.Equal(0, doc.Sections[0].Index);
            Assert.Equal(1, doc.Sections[1].Index);
            Assert.Equal(2, doc.Sections[0].Lines.Count);
            Assert.Equal(1, doc.Sections[0].Lines[0].LineNumber);
            Assert.Equal(2, doc.Sections[0].Lines[1].LineNumber);
            Assert.Equal(4, doc.Sections[1].Lines[0].LineNumber);
            Assert.Equal(5, doc.Sections[1].Lines[1].LineNumber);
        }
        /// <summary>
        /// Proves that parsing a simple text produces numbered lines in order.
        /// </summary>
        [Fact]
        public void Parse_SimpleText_NumbersLines()
        {
            TextDocument doc = TextDocument.Parse("Line 1\nLine 2\nLine 3");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal(1, doc.Lines[0].LineNumber);
            Assert.Equal(Line1, doc.Lines[0].Text);
            Assert.Equal(2, doc.Lines[1].LineNumber);
            Assert.Equal(Line2, doc.Lines[1].Text);
            Assert.Equal(3, doc.Lines[2].LineNumber);
            Assert.Equal(Line3, doc.Lines[2].Text);
        }

        /// <summary>
        /// Proves that the Stream overload does not dispose the stream; the caller owns it.
        /// </summary>
        [Fact]
        public void Parse_Stream_DoesNotDispose()
        {
            System.IO.MemoryStream stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("Line 1\nLine 2"));
            TextDocument doc = TextDocument.Parse(stream, System.Text.Encoding.UTF8);

            Assert.True(stream.CanRead);
            Assert.Equal(2, doc.Lines.Count);
            stream.Dispose();
        }

        /// <summary>
        /// Proves that Stream overload reads to end and produces the same result.
        /// </summary>
        [Fact]
        public void Parse_Stream_SameResult()
        {
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("Line 1\nLine 2")))
            {
                TextDocument doc = TextDocument.Parse(stream, System.Text.Encoding.UTF8);

                Assert.Equal(2, doc.Lines.Count);
                Assert.Equal(Line1, doc.Lines[0].Text);
                Assert.Equal(Line2, doc.Lines[1].Text);
            }
        }

        /// <summary>
        /// Proves that trailing blank lines create no section.
        /// </summary>
        [Fact]
        public void Parse_TrailingBlanks_NoSection()
        {
            TextDocument doc = TextDocument.Parse("Line 1\nLine 2\n\n");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal(3, doc.Lines[2].LineNumber);
            Assert.Equal("", doc.Lines[2].Text);
            Assert.Single(doc.Sections);
            Assert.Equal(2, doc.Sections[0].Lines.Count);
        }

        /// <summary>
        /// Proves that Unicode text (Hebrew and emoji) is preserved correctly.
        /// </summary>
        [Fact]
        public void Parse_Unicode_PreservesText()
        {
            string text = "שלום 🌍\nHello 👋\nWorld";
            TextDocument doc = TextDocument.Parse(text);

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal("שלום 🌍", doc.Lines[0].Text);
            Assert.Equal("Hello 👋", doc.Lines[1].Text);
            Assert.Equal("World", doc.Lines[2].Text);
        }

        /// <summary>
        /// Proves that whitespace-only lines are blank and create no section.
        /// </summary>
        [Fact]
        public void Parse_WhitespaceOnlyLines_AreBlank()
        {
            TextDocument doc = TextDocument.Parse("Line 1\n   \nLine 3");

            Assert.Equal(3, doc.Lines.Count);
            Assert.Equal("   ", doc.Lines[1].Text);
            Assert.Equal(2, doc.Sections.Count);
            Assert.Single(doc.Sections[0].Lines);
            Assert.Single(doc.Sections[1].Lines);
        }
    }
}
