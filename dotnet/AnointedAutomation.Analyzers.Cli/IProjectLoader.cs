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

    /// <summary>
    /// One loaded project: its compilation and the .editorconfig options the rules read.
    /// </summary>
    internal sealed class LoadedProject
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LoadedProject"/> class.
        /// </summary>
        /// <param name="name">The project name.</param>
        /// <param name="filePath">The project file path, or null.</param>
        /// <param name="compilation">The project compilation.</param>
        /// <param name="options">The analyzer options, carrying .editorconfig and the build properties.</param>
        public LoadedProject(string name, string? filePath, Compilation compilation, AnalyzerConfigOptionsProvider options)
        {
            Name = name;
            FilePath = filePath;
            Compilation = compilation;
            Options = options;
        }

        /// <summary>
        /// Gets the project compilation.
        /// </summary>
        public Compilation Compilation { get; }

        /// <summary>
        /// Gets the project file path, or null.
        /// </summary>
        public string? FilePath { get; }

        /// <summary>
        /// Gets the project name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the analyzer options of the project.
        /// </summary>
        public AnalyzerConfigOptionsProvider Options { get; }
    }
}
