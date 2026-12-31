// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The members of one source file that need documentation.
    /// </summary>
    public sealed class DocFileWork
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocFileWork"/> class.
        /// </summary>
        /// <param name="filePath">The full path of the file.</param>
        /// <param name="items">The items, ordered by where they start.</param>
        public DocFileWork(string filePath, IReadOnlyList<DocWorkItem> items)
        {
            FilePath = filePath;
            Items = items;
        }

        /// <summary>
        /// Gets the full path of the file.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Gets the items, ordered by where they start.
        /// </summary>
        public IReadOnlyList<DocWorkItem> Items { get; }
    }
}
