// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Loads the projects of a solution or a project file. The tool talks to this interface so its own tests can run
    /// without MSBuild, and so a project that fails to load is a recorded failure rather than a crash.
    /// </summary>
    internal interface IProjectLoader
    {
        /// <summary>
        /// Loads every project under a path.
        /// </summary>
        /// <param name="path">The .sln, .slnx or .csproj to load.</param>
        /// <param name="cancellationToken">The token that stops the load.</param>
        /// <returns>The loaded projects and the failures, both possibly empty.</returns>
        Task<ProjectLoadResult> LoadAsync(string path, CancellationToken cancellationToken);
    }
}
