// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers.Cli;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli.Tests
{

    /// <summary>
    /// A loader that returns the projects and failures a test hands it, so the tool's load handling is tested without
    /// MSBuild and without a restore.
    /// </summary>
    internal sealed class FakeProjectLoader : IProjectLoader
    {
        private readonly List<string> failures = new List<string>();
        private readonly List<LoadedProject> projects = new List<LoadedProject>();

        /// <summary>
        /// Adds a project the load returns.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <returns>This loader, for chaining.</returns>
        public FakeProjectLoader Add(LoadedProject project)
        {
            projects.Add(project);
            return this;
        }

        /// <summary>
        /// Adds a failure the load records, as a project MSBuild could not load.
        /// </summary>
        /// <param name="message">The message, which names the project path.</param>
        /// <returns>This loader, for chaining.</returns>
        public FakeProjectLoader AddFailure(string message)
        {
            failures.Add(message);
            return this;
        }

        /// <summary>
        /// Returns what the test handed over.
        /// </summary>
        /// <param name="path">The path, ignored.</param>
        /// <param name="cancellationToken">The token that stops the load.</param>
        /// <returns>The projects and failures.</returns>
        public Task<ProjectLoadResult> LoadAsync(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProjectLoadResult result = new ProjectLoadResult();
            result.Projects.AddRange(projects);
            result.Failures.AddRange(failures);
            return Task.FromResult(result);
        }
    }
}
