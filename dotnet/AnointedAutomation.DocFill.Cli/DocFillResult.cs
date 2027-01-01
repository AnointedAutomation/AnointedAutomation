// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// What a run got: the proposals by file, and the files that failed.
    /// </summary>
    public sealed class DocFillResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocFillResult"/> class.
        /// </summary>
        /// <param name="proposals">The proposals by file.</param>
        /// <param name="failedFiles">The files whose calls or answers failed.</param>
        public DocFillResult(
            IReadOnlyDictionary<string, IReadOnlyList<DocProposal>> proposals,
            IReadOnlyList<string> failedFiles)
        {
            Proposals = proposals;
            FailedFiles = failedFiles;
        }

        /// <summary>
        /// Gets the files whose calls or answers failed.
        /// </summary>
        public IReadOnlyList<string> FailedFiles { get; }

        /// <summary>
        /// Gets the proposals by file.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<DocProposal>> Proposals { get; }
    }
}
