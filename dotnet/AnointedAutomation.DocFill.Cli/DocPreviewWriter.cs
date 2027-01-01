// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Writes the proposals of a dry run as Markdown.
    /// </summary>
    public sealed class DocPreviewWriter
    {
        /// <summary>The encoding of the preview.</summary>
        private readonly Encoding utf8 = new UTF8Encoding(false);

        /// <summary>
        /// Formats one proposal: its DocId and place, then each tag.
        /// </summary>
        /// <param name="proposal">The proposal.</param>
        /// <returns>The block.</returns>
        public static string Format(DocProposal proposal)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            IEnumerable<string> tags = proposal.Item.NeededTags
                .Select(key => "- " + key + ": " + proposal.Tags[key].ReplaceLineEndings(" "));
            return "### " + proposal.Item.DocId + " (line " + proposal.Item.Line + ")\n" + string.Join("\n", tags) + "\n";
        }

        /// <summary>
        /// Writes the preview file.
        /// </summary>
        /// <param name="path">The preview file.</param>
        /// <param name="proposals">The proposals by file.</param>
        /// <param name="ct">The token that stops the write.</param>
        public async Task Write(
            string path,
            IReadOnlyDictionary<string, IReadOnlyList<DocProposal>> proposals,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(path);
            ArgumentNullException.ThrowIfNull(proposals);
            StringBuilder text = new StringBuilder("# anointed-docfill preview\n");
            foreach (KeyValuePair<string, IReadOnlyList<DocProposal>> file in proposals)
            {
                text.Append("\n## ").Append(file.Key).Append("\n\n");
                text.AppendJoin("\n", file.Value.Select(Format));
            }

            await AtomicFile.Write(path, text.ToString(), utf8, ct).ConfigureAwait(false);
        }
    }
}
