// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// A parsed plain-text document: numbered lines and the blank-line separated sections built from them.
    /// </summary>
    public sealed class TextDocument
    {
        private readonly IReadOnlyList<DocumentLine> lines;
        private readonly IReadOnlyList<DocumentSection> sections;

        /// <summary>Creates a document from its lines and sections.</summary>
        /// <param name="lines">Every line of the text, in order.</param>
        /// <param name="sections">The blank-line separated sections.</param>
        private TextDocument(IReadOnlyList<DocumentLine> lines, IReadOnlyList<DocumentSection> sections)
        {
            this.lines = lines;
            this.sections = sections;
        }

        /// <summary>
        /// The lines of the document in original order, numbered from 1.
        /// </summary>
        public IReadOnlyList<DocumentLine> Lines
        {
            get { return lines; }
        }

        /// <summary>
        /// The sections of the document in original order, each a run of non-blank lines between blank lines.
        /// </summary>
        public IReadOnlyList<DocumentSection> Sections
        {
            get { return sections; }
        }

        /// <summary>
        /// Parses text into numbered lines and blank-line separated sections. <c>\r\n</c>, <c>\n</c> and <c>\r</c> all
        /// end a line. A line that is empty or whitespace only is blank. Leading and trailing blank lines create no
        /// section.
        /// </summary>
        /// <param name="text">The text to parse.</param>
        /// <returns>The parsed document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public static TextDocument Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<DocumentLine> parsedLines = new List<DocumentLine>();
            int lineNumber = 1;
            int start = 0;
            int index = 0;
            while (index < text.Length)
            {
                char current = text[index];
                if (current == '\r' || current == '\n')
                {
                    parsedLines.Add(new DocumentLine(lineNumber, text.Substring(start, index - start)));
                    lineNumber++;
                    if (current == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        index++;
                    }

                    index++;
                    start = index;
                }
                else
                {
                    index++;
                }
            }

            if (start < text.Length)
            {
                parsedLines.Add(new DocumentLine(lineNumber, text.Substring(start)));
            }

            List<DocumentSection> builtSections = BuildSections(parsedLines);
            return new TextDocument(parsedLines.AsReadOnly(), builtSections.AsReadOnly());
        }

        /// <summary>
        /// Reads a stream with the supplied encoding and parses the text. The stream is read to its end and is never
        /// disposed; the caller owns it.
        /// </summary>
        /// <param name="stream">The stream to read.</param>
        /// <param name="encoding">The encoding to use. No default is applied and a byte order mark is not checked.</param>
        /// <returns>The parsed document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stream"/> or <paramref name="encoding"/> is null.</exception>
        public static TextDocument Parse(Stream stream, Encoding encoding)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (encoding == null)
            {
                throw new ArgumentNullException(nameof(encoding));
            }

            using (StreamReader reader = new StreamReader(stream, encoding, false, 4096, true))
            {
                return Parse(reader.ReadToEnd());
            }
        }

        /// <summary>Groups consecutive non-blank lines into sections.</summary>
        /// <param name="parsedLines">The lines of the document.</param>
        /// <returns>The sections in order.</returns>
        private static List<DocumentSection> BuildSections(List<DocumentLine> parsedLines)
        {
            List<DocumentSection> builtSections = new List<DocumentSection>();
            List<DocumentLine> currentSectionLines = new List<DocumentLine>();
            foreach (DocumentLine line in parsedLines)
            {
                if (string.IsNullOrWhiteSpace(line.Text))
                {
                    if (currentSectionLines.Count > 0)
                    {
                        builtSections.Add(new DocumentSection(builtSections.Count, currentSectionLines.AsReadOnly()));
                        currentSectionLines = new List<DocumentLine>();
                    }
                }
                else
                {
                    currentSectionLines.Add(line);
                }
            }

            if (currentSectionLines.Count > 0)
            {
                builtSections.Add(new DocumentSection(builtSections.Count, currentSectionLines.AsReadOnly()));
            }

            return builtSections;
        }
    }
}
