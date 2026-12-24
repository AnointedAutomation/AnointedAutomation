// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Loads a solution or a project with <see cref="MSBuildWorkspace"/>, so the analyzed repository needs neither the
    /// analyzer package nor this tool. A project that fails to load is logged and skipped; the rest still run.
    /// </summary>
    internal sealed class MsBuildProjectLoader : IProjectLoader
    {
<<<<<<< HEAD
        internal const string ProjectLoadErrorSuffix = "' could not be loaded.";
=======
>>>>>>> 57f469b4 (Fix AA0020 duplicate declarations and drop out-of-scope HTML speedup)
        private const string ProjectLogPrefix = "anointed-analyze: the project '";
        private static readonly object LocatorLock = new object();
        private static bool locatorRegistered;
        private readonly TimeSpan projectTimeout;

        /// <summary>
        /// Initializes a new instance of the <see cref="MsBuildProjectLoader"/> class with a two-minute per-project
        /// timeout.
        /// </summary>
        public MsBuildProjectLoader()
            : this(TimeSpan.FromMinutes(2))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MsBuildProjectLoader"/> class with a chosen per-project timeout.
        /// </summary>
        /// <param name="projectTimeout">How long one project may take to load.</param>
        internal MsBuildProjectLoader(TimeSpan projectTimeout)
        {
            this.projectTimeout = projectTimeout;
        }

        /// <summary>
        /// Loads every project under a path.
        /// </summary>
        /// <param name="path">The .sln, .slnx or .csproj to load.</param>
        /// <param name="cancellationToken">The token that stops the load.</param>
        /// <returns>The loaded projects and the failures.</returns>
        public async Task<ProjectLoadResult> LoadAsync(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProjectLoadResult result = new ProjectLoadResult();
            RegisterLocator();
            using (MSBuildWorkspace workspace = MSBuildWorkspace.Create())
            {
                workspace.RegisterWorkspaceFailedHandler(args => Collect(result, args.Diagnostic));
                Solution solution;
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    timeout.CancelAfter(projectTimeout);
                    try
                    {
                        solution = await OpenAsync(workspace, path, result, timeout.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        LogMessage.Warning("anointed-analyze: '" + path + "' timed out while opening; skipped.");
                        result.Failures.Add(path + ": the path timed out while opening.");
                        return result;
                    }
                }

                foreach (Project project in solution.Projects)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!string.Equals(project.Language, LanguageNames.CSharp, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        timeout.CancelAfter(projectTimeout);
                        try
                        {
                            await LoadProjectAsync(project, result, timeout.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                        {
                            LogMessage.Warning(
                                ProjectLogPrefix + Describe(project) + "' timed out while loading; skipped.");
                            result.Failures.Add(Describe(project) + ": the project timed out while loading.");
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Builds the analyzer options of a project: its .editorconfig documents plus the build properties the rules
        /// read, so <c>aa0001.allow_in_tests</c> and a test project behave as they do in a build.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <param name="cancellationToken">The token that stops the read.</param>
        /// <returns>The options provider.</returns>
        private static async Task<AnalyzerConfigOptionsProvider> BuildOptionsAsync(Project project, CancellationToken cancellationToken)
        {
            Dictionary<string, string> buildProperties = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["build_property.IsTestProject"] = IsTestProject(project) ? "true" : "false"
            };

            ImmutableArray<AnalyzerConfig>.Builder configs = ImmutableArray.CreateBuilder<AnalyzerConfig>();
            foreach (AnalyzerConfigDocument document in project.AnalyzerConfigDocuments)
            {
                SourceText text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
                configs.Add(AnalyzerConfig.Parse(text, document.FilePath));
            }

            if (configs.Count == 0)
            {
                return new ProjectOptionsProvider(buildProperties, set: null);
            }

            try
            {
                AnalyzerConfigSet set = AnalyzerConfigSet.Create(configs.ToImmutable());
                return new ProjectOptionsProvider(buildProperties, set);
            }
            catch (ArgumentException ex)
            {
                // A malformed .editorconfig must not stop the sweep: the rules then read the build properties only,
                // which is the same state as a repository without an .editorconfig.
                LogMessage.Warning(
                    "anointed-analyze: the .editorconfig of '" + Describe(project) + "' could not be read; the build properties are used.",
                    ex);
                return new ProjectOptionsProvider(buildProperties, set: null);
            }
        }

        /// <summary>
        /// Records a workspace diagnostic: a failure names the project MSBuild could not load and is skipped, a
        /// warning is logged and the run continues.
        /// </summary>
        /// <param name="result">Where the failure goes.</param>
        /// <param name="diagnostic">The workspace diagnostic.</param>
        private static void Collect(ProjectLoadResult result, WorkspaceDiagnostic diagnostic)
        {
            if (diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
            {
                LogMessage.Warning("anointed-analyze: " + diagnostic.Message);
                result.Failures.Add(diagnostic.Message);
                return;
            }

            LogMessage.Warning("anointed-analyze: " + diagnostic.Message);
        }

        /// <summary>
        /// Names a project for a log line.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <returns>The project file path, or the project name.</returns>
        private static string Describe(Project project)
        {
            if (project.FilePath != null)
            {
                return project.FilePath;
            }

            return project.Name;
        }

        /// <summary>
        /// Decides whether a project is a test project, by the same name rule the analyzer props use.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <returns>True for a test project.</returns>
        private static bool IsTestProject(Project project)
        {
            return project.Name.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase)
                || project.Name.EndsWith(".Test", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Loads one project and adds it, or records its failure.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <param name="result">Where the project or its failure goes.</param>
        /// <param name="cancellationToken">The token that stops the load.</param>
        private static async Task LoadProjectAsync(Project project, ProjectLoadResult result, CancellationToken cancellationToken)
        {
            try
            {
                Compilation? compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
                if (compilation == null)
                {
                    result.Failures.Add(Describe(project) + ": the project has no compilation.");
                    return;
                }

                result.Projects.Add(new LoadedProject(
                    project.Name,
                    project.FilePath,
                    compilation,
                    await BuildOptionsAsync(project, cancellationToken).ConfigureAwait(false)));
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Warning(ProjectLogPrefix + Describe(project) + ProjectLoadErrorSuffix, ex);
                RecordLoadFailure(project, result, ex);
            }
            catch (IOException ex)
            {
                LogMessage.Warning(ProjectLogPrefix + Describe(project) + ProjectLoadErrorSuffix, ex);
                RecordLoadFailure(project, result, ex);
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Warning(ProjectLogPrefix + Describe(project) + ProjectLoadErrorSuffix, ex);
                RecordLoadFailure(project, result, ex);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning(ProjectLogPrefix + Describe(project) + ProjectLoadErrorSuffix, ex);
                RecordLoadFailure(project, result, ex);
            }
        }

        /// <summary>
        /// Opens the solution or the single project the path names.
        /// </summary>
        /// <param name="workspace">The workspace.</param>
        /// <param name="path">The path to open.</param>
        /// <param name="result">Where a failure goes.</param>
        /// <param name="cancellationToken">The token that stops the open.</param>
        /// <returns>The solution, or an empty one when the path named neither a solution nor a project.</returns>
        private static async Task<Solution> OpenAsync(
            MSBuildWorkspace workspace,
            string path,
            ProjectLoadResult result,
            CancellationToken cancellationToken)
        {
            string extension = Path.GetExtension(path);
            if (string.Equals(extension, ".sln", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".slnx", StringComparison.OrdinalIgnoreCase))
            {
                return await workspace.OpenSolutionAsync(path, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (string.Equals(extension, ".csproj", StringComparison.OrdinalIgnoreCase))
            {
                Project project = await workspace.OpenProjectAsync(path, cancellationToken: cancellationToken).ConfigureAwait(false);
                return project.Solution;
            }

            result.Failures.Add(path + ": the path is not a .sln, .slnx or .csproj file.");
            return workspace.CurrentSolution;
        }

        /// <summary>
        /// Records a project that could not be loaded and adds the failure so the run reports it and continues with the
        /// projects it could load.
        /// </summary>
        /// <param name="project">The project that could not be loaded.</param>
        /// <param name="result">Where the project or its failure goes.</param>
        /// <param name="ex">The exception the load threw.</param>
        private static void RecordLoadFailure(Project project, ProjectLoadResult result, Exception ex)
        {
            result.Failures.Add(Describe(project) + ": " + ex.Message);
        }

        /// <summary>
        /// Registers the installed MSBuild once per process, before any MSBuild type loads.
        /// </summary>
        private static void RegisterLocator()
        {
            lock (LocatorLock)
            {
                if (locatorRegistered)
                {
                    return;
                }

                MSBuildLocator.RegisterDefaults();
                locatorRegistered = true;
            }
        }
    }
}
