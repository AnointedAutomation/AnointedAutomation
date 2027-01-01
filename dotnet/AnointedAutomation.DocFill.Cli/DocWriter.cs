// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Writes accepted proposals into one source file, keeping its encoding and line endings.
    /// </summary>
    public sealed class DocWriter
    {
        /// <summary>UTF-8 without a byte order mark, which fails on bytes it cannot read instead of replacing them.</summary>
        private readonly Encoding strictUtf8 = new UTF8Encoding(false, true);

        /// <summary>
        /// Writes the proposals. A file that changed since the scan is left alone.
        /// </summary>
        /// <param name="filePath">The source file.</param>
        /// <param name="accepted">The proposals for members of that file.</param>
        /// <param name="ct">The token that stops the write.</param>
        /// <returns>How many members were written.</returns>
        public async Task<int> Write(string filePath, IReadOnlyList<DocProposal> accepted, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            ArgumentNullException.ThrowIfNull(accepted);
            if (accepted.Count == 0)
            {
                return 0;
            }

            string text;
            Encoding encoding;
            using (StreamReader reader = new StreamReader(filePath, strictUtf8, detectEncodingFromByteOrderMarks: true))
            {
                text = await reader.ReadToEndAsync(ct).ConfigureAwait(false);
                encoding = reader.CurrentEncoding;
            }

            SourceText source = await accepted[0].Item.Declaration.Node.SyntaxTree.GetTextAsync(ct).ConfigureAwait(false);
            if (!string.Equals(text, source.ToString(), StringComparison.Ordinal))
            {
                LogMessage.Warning("anointed-docfill: '" + filePath + "' changed since the scan; not written.");
                return 0;
            }

            List<TextChange> changes = accepted
                .Select(DocCommentEdit.For)
                .OfType<TextChange>()
                .OrderBy(change => change.Span.Start)
                .ToList();
            if (changes.Count == 0)
            {
                return 0;
            }

            await AtomicFile.Write(filePath, source.WithChanges(changes).ToString(), encoding, ct).ConfigureAwait(false);
            return changes.Count;
        }
    }
}
