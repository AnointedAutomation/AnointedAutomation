// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The text proposed for the needed tags of one member.
    /// </summary>
    public sealed class DocProposal
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocProposal"/> class.
        /// </summary>
        /// <param name="item">The member.</param>
        /// <param name="tags">Plain text by tag key; it is escaped when written.</param>
        public DocProposal(DocWorkItem item, IReadOnlyDictionary<string, string> tags)
        {
            Item = item;
            Tags = tags;
        }

        /// <summary>
        /// Gets the member.
        /// </summary>
        public DocWorkItem Item { get; }

        /// <summary>
        /// Gets the plain text by tag key.
        /// </summary>
        public IReadOnlyDictionary<string, string> Tags { get; }
    }
}
