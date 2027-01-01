// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// One member whose doc comment is missing or has missing or blank tags.
    /// </summary>
    public sealed class DocWorkItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocWorkItem"/> class.
        /// </summary>
        /// <param name="filePath">The full path of the file that declares the member.</param>
        /// <param name="line">The one-based line the declaration starts on.</param>
        /// <param name="docId">The documentation comment id of the symbol.</param>
        /// <param name="kind">The kind of symbol.</param>
        /// <param name="neededTags">The tag keys to write.</param>
        /// <param name="contentHash">The hash of the declaration, see <see cref="ContentHasher"/>.</param>
        /// <param name="declaration">The syntax and symbol of the member.</param>
        public DocWorkItem(
            string filePath,
            int line,
            string docId,
            SymbolKind kind,
            IReadOnlyList<string> neededTags,
            string contentHash,
            DocDeclaration declaration)
        {
            FilePath = filePath;
            Line = line;
            DocId = docId;
            Kind = kind;
            NeededTags = neededTags;
            ContentHash = contentHash;
            Declaration = declaration;
        }

        /// <summary>
        /// Gets the hash of the declaration.
        /// </summary>
        public string ContentHash { get; }

        /// <summary>
        /// Gets the syntax and symbol of the member.
        /// </summary>
        public DocDeclaration Declaration { get; }

        /// <summary>
        /// Gets the documentation comment id of the symbol.
        /// </summary>
        public string DocId { get; }

        /// <summary>
        /// Gets the full path of the file that declares the member.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Gets the kind of symbol.
        /// </summary>
        public SymbolKind Kind { get; }

        /// <summary>
        /// Gets the one-based line the declaration starts on.
        /// </summary>
        public int Line { get; }

        /// <summary>
        /// Gets the tag keys to write: <c>summary</c>, <c>returns</c>, <c>param:name</c> and <c>typeparam:name</c>.
        /// </summary>
        public IReadOnlyList<string> NeededTags { get; }
    }
}
