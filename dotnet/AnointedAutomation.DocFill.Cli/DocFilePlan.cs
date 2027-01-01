// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// What one file needs: the answers already cached and the calls still to make.
    /// </summary>
    public sealed class DocFilePlan
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocFilePlan"/> class.
        /// </summary>
        /// <param name="filePath">The file.</param>
        /// <param name="cached">The proposals answered from the cache.</param>
        /// <param name="prompts">The calls to make.</param>
        public DocFilePlan(string filePath, IReadOnlyList<DocProposal> cached, IReadOnlyList<DocPrompt> prompts)
        {
            FilePath = filePath;
            Cached = cached;
            Prompts = prompts;
        }

        /// <summary>
        /// Gets the proposals answered from the cache.
        /// </summary>
        public IReadOnlyList<DocProposal> Cached { get; }

        /// <summary>
        /// Gets the file.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Gets the calls to make.
        /// </summary>
        public IReadOnlyList<DocPrompt> Prompts { get; }
    }
}
