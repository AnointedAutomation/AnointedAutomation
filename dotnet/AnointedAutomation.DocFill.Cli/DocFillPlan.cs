// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The calls a run will make, counted before the first one.
    /// </summary>
    public sealed class DocFillPlan
    {
        /// <summary>The most calls the run may make.</summary>
        private readonly int maxCalls;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocFillPlan"/> class.
        /// </summary>
        /// <param name="files">The files.</param>
        /// <param name="maxCalls">The most calls the run may make.</param>
        public DocFillPlan(IReadOnlyList<DocFilePlan> files, int maxCalls)
        {
            Files = files;
            this.maxCalls = maxCalls;
        }

        /// <summary>
        /// Gets how many calls the run will make.
        /// </summary>
        public int CallCount => Files.Sum(file => file.Prompts.Count);

        /// <summary>
        /// Gets whether the run would make more calls than it may.
        /// </summary>
        public bool ExceedsCallLimit => CallCount > maxCalls;

        /// <summary>
        /// Gets the files.
        /// </summary>
        public IReadOnlyList<DocFilePlan> Files { get; }
    }
}
