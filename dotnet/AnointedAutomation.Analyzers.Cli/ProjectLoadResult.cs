// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{

    /// <summary>
    /// The outcome of a load: the projects that compiled and the failures the run reports.
    /// </summary>
    internal sealed class ProjectLoadResult
    {
        /// <summary>
        /// Gets the failures, each naming the project path and the MSBuild message.
        /// </summary>
        public List<string> Failures { get; } = new List<string>();

        /// <summary>
        /// Gets the projects that loaded.
        /// </summary>
        public List<LoadedProject> Projects { get; } = new List<LoadedProject>();
    }
}
