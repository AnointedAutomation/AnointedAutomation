// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{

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
