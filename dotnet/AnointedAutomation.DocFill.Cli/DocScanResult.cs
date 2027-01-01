// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// What a scan found: the work, and the files that still have findings no work item covers.
    /// </summary>
    internal sealed class DocScanResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocScanResult"/> class.
        /// </summary>
        /// <param name="files">The files that have work.</param>
        /// <param name="findingFiles">The files with a finding on an existing doc comment (AA0009 or AA0010).</param>
        public DocScanResult(IReadOnlyList<DocFileWork> files, IReadOnlySet<string> findingFiles)
        {
            Files = files;
            FindingFiles = findingFiles;
        }

        /// <summary>
        /// Gets the files that have work, ordered by path.
        /// </summary>
        public IReadOnlyList<DocFileWork> Files { get; }

        /// <summary>
        /// Gets the files with a finding on an existing doc comment.
        /// </summary>
        public IReadOnlySet<string> FindingFiles { get; }
    }
}
