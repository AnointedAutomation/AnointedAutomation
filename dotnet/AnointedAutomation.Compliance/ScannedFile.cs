// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One text file read from the checkout, with the tokens a collector looks for.
    /// </summary>
    internal sealed class ScannedFile
    {

        /// <summary>
        /// The checkout the text is read from on demand, or null when the text was given.
        /// </summary>
        private readonly CollectorContext? context;

        /// <summary>
        /// The text given at creation, or null when it is read on demand.
        /// </summary>
        private readonly string? fixedText;
        /// <summary>
        /// Creates a scanned file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="text">The text of the file.</param>
        public ScannedFile(string path, string text)
        {
            Path = path;
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            fixedText = text;
        }

        /// <summary>
        /// Creates a scanned file whose text is read on demand through the checkout's bounded text cache, so a scan of
        /// a large checkout holds paths, not every file, in memory.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="context">The checkout the file is read from.</param>
        public ScannedFile(string path, CollectorContext context)
        {
            Path = path;
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            this.context = context;
        }

        /// <summary>
        /// The repository relative path of the file.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// The text of the file, read on demand when it was not given.
        /// </summary>
        /// <exception cref="UnreadableFileException">The read failed: the reader logs why and lists the path in
        /// <see cref="ScanScope.UnreadableFiles"/>, and the collector fails rather than scanning empty text.</exception>
        public string Text
        {
            get
            {
                if (fixedText != null)
                {
                    return fixedText;
                }

                if (context == null)
                {
                    throw new InvalidOperationException("The scanned file '" + Path + "' has neither text nor a checkout to read it from.");
                }

                return context.ReadScannedText(Path);
            }
        }

        /// <summary>
        /// Tells whether the text contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs.</returns>
        public bool Contains(string token)
        {
            return Text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Finds the one based line of the first occurrence of a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The one based line, or 0 when the token is absent.</returns>
        public int LineOf(string token)
        {
            string text = Text;
            int index = text.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return 0;
            }

            int line = 1;
            for (int i = 0; i < index; i++)
            {
                if (text[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }

        /// <summary>
        /// Finds the line of the first token that occurs in the file.
        /// </summary>
        /// <param name="tokens">The tokens to look for, in order.</param>
        /// <returns>The one based line of the first token found, or 0 when none occurs.</returns>
        public int LineOfAny(params string[] tokens)
        {
            int line = 0;
            foreach (string token in tokens)
            {
                int candidate = LineOf(token);
                if (candidate > 0 && (line == 0 || candidate < line))
                {
                    line = candidate;
                }
            }

            return line;
        }
    }
}
