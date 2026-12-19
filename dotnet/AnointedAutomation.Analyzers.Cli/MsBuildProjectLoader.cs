// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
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
        private static readonly object LocatorLock = new object();
        private static bool locatorRegistered;

        /// <summary>
        /// Loads every project under a path.
        /// </summary>
        /// <param name="path">The .sln, .slnx or .csproj to load.</param>
        /// <returns>The loaded projects and the failures.</returns>
        public ProjectLoadResult Load(string path)
        {
            ProjectLoadResult result = new ProjectLoadResult();
            RegisterLocator();
            using (MSBuildWorkspace workspace = MSBuildWorkspace.Create())
            {
                workspace.RegisterWorkspaceFailedHandler(args => Collect(result, args.Diagnostic));
                Solution solution = Open(workspace, path, result);
                foreach (Project project in solution.Projects)
                {
                    if (!string.Equals(project.Language, LanguageNames.CSharp, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    LoadProject(project, result);
                }
            }

            return result;
        }

        /// <summary>
        /// Builds the analyzer options of a project: its .editorconfig documents plus the build properties the rules
        /// read, so <c>aa0001.allow_in_tests</c> and a test project behave as they do in a build.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <returns>The options provider.</returns>
        private static AnalyzerConfigOptionsProvider BuildOptions(Project project)
        {
            Dictionary<string, string> buildProperties = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["build_property.IsTestProject"] = IsTestProject(project) ? "true" : "false"
            };

            ImmutableArray<AnalyzerConfig>.Builder configs = ImmutableArray.CreateBuilder<AnalyzerConfig>();
            foreach (AnalyzerConfigDocument document in project.AnalyzerConfigDocuments)
            {
                SourceText text = document.GetTextAsync().GetAwaiter().GetResult();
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
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(
                        "anointed-analyze: the .editorconfig of '" + Describe(project) + "' could not be read; the build properties are used.", ex));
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
                Console.Error.WriteLine("anointed-analyze: " + diagnostic.Message);
                result.Failures.Add(diagnostic.Message);
                return;
            }

            Console.Error.WriteLine("anointed-analyze: " + diagnostic.Message);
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
        private static void LoadProject(Project project, ProjectLoadResult result)
        {
            try
            {
                Compilation? compilation = project.GetCompilationAsync().GetAwaiter().GetResult();
                if (compilation == null)
                {
                    result.Failures.Add(Describe(project) + ": the project has no compilation.");
                    return;
                }

                result.Projects.Add(new LoadedProject(
                    project.Name,
                    project.FilePath,
                    compilation,
                    BuildOptions(project)));
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ProjectLoadMessage(project), ex));
                RecordLoadFailure(project, result, ex);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ProjectLoadMessage(project), ex));
                RecordLoadFailure(project, result, ex);
            }
            catch (NotSupportedException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ProjectLoadMessage(project), ex));
                RecordLoadFailure(project, result, ex);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ProjectLoadMessage(project), ex));
                RecordLoadFailure(project, result, ex);
            }
        }

        /// <summary>
        /// Opens the solution or the single project the path names.
        /// </summary>
        /// <param name="workspace">The workspace.</param>
        /// <param name="path">The path to open.</param>
        /// <param name="result">Where a failure goes.</param>
        /// <returns>The solution, or an empty one when the path named neither a solution nor a project.</returns>
        private static Solution Open(MSBuildWorkspace workspace, string path, ProjectLoadResult result)
        {
            string extension = Path.GetExtension(path);
            if (string.Equals(extension, ".sln", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".slnx", StringComparison.OrdinalIgnoreCase))
            {
                return workspace.OpenSolutionAsync(path).GetAwaiter().GetResult();
            }

            if (string.Equals(extension, ".csproj", StringComparison.OrdinalIgnoreCase))
            {
                Project project = workspace.OpenProjectAsync(path).GetAwaiter().GetResult();
                return project.Solution;
            }

            result.Failures.Add(path + ": the path is not a .sln, .slnx or .csproj file.");
            return workspace.CurrentSolution;
        }

        /// <summary>
        /// Builds the warning text for a project that could not be loaded.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <returns>The warning text.</returns>
        private static string ProjectLoadMessage(Project project)
        {
            return "anointed-analyze: the project '" + Describe(project) + "' could not be loaded.";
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
