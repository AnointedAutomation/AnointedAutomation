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
    /// A temporary repository and the fake loader the tests feed the tool, so every test runs without MSBuild.
    /// </summary>
    internal sealed class TestProject : IDisposable
    {
        private readonly string root;
        private readonly List<(string Path, string Source)> files = new List<(string Path, string Source)>();

        /// <summary>
        /// Initializes a new instance of the <see cref="TestProject"/> class over a new temporary folder with a dummy
        /// solution file, so the command's path check passes.
        /// </summary>
        public TestProject()
        {
            root = Path.Combine(Path.GetTempPath(), "anointed-analyze-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "Fixture.sln"), string.Empty);
        }

        /// <summary>
        /// Gets the repository root.
        /// </summary>
        public string Root => root;

        /// <summary>
        /// Gets the dummy solution the commands name.
        /// </summary>
        public string Solution => Path.Combine(root, "Fixture.sln");

        /// <summary>
        /// Adds a source file to the one project of the fake loader.
        /// </summary>
        /// <param name="relativePath">The path below the root.</param>
        /// <param name="source">The source text.</param>
        /// <returns>This project, for chaining.</returns>
        public TestProject AddFile(string relativePath, string source)
        {
            string full = Path.Combine(root, relativePath);
            string? directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(full, source);
            files.Add((full, source));
            return this;
        }

        /// <summary>
        /// Builds the one loaded project of the fake loader.
        /// </summary>
        /// <param name="assemblyName">The assembly name, which decides whether AA0001 treats it as a test project.</param>
        /// <returns>The loaded project.</returns>
        public LoadedProject Load(string assemblyName)
        {
            List<SyntaxTree> trees = new List<SyntaxTree>();
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
            foreach ((string path, string source) in files)
            {
                trees.Add(CSharpSyntaxTree.ParseText(source, parseOptions, path));
            }

            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                trees,
                References(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            Dictionary<string, string> buildProperties = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["build_property.IsTestProject"] = assemblyName.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase) ? "true" : "false"
            };
            return new LoadedProject(
                assemblyName,
                Path.Combine(root, assemblyName + ".csproj"),
                compilation,
                new ProjectOptionsProvider(buildProperties, set: null));
        }

        /// <summary>
        /// Deletes the temporary folder.
        /// </summary>
        public void Dispose()
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException ex)
            {
                // A locked file leaves the temp folder behind; the run itself already passed.
                AnointedAutomation.Optimization.Logging.LogMessage.Warning(
                    "TestProject.Dispose: the temp folder '" + root + "' could not be deleted.",
                    ex);
            }
        }

        /// <summary>
        /// Builds the metadata references a compilation needs: the framework the test runner itself uses.
        /// </summary>
        /// <returns>The references.</returns>
        private static List<MetadataReference> References()
        {
            List<MetadataReference> references = new List<MetadataReference>();
            string? paths = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (paths == null)
            {
                return references;
            }

            foreach (string path in paths.Split(Path.PathSeparator))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }

            return references;
        }
    }

    /// <summary>
    /// A loader that returns the projects and failures a test hands it, so the tool's load handling is tested without
    /// MSBuild and without a restore.
    /// </summary>
    internal sealed class FakeProjectLoader : IProjectLoader
    {
        private readonly List<LoadedProject> projects = new List<LoadedProject>();
        private readonly List<string> failures = new List<string>();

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

    /// <summary>
    /// Runs the tool with writers a test can read.
    /// </summary>
    internal static class Runner
    {
        /// <summary>
        /// Runs the tool and returns its exit code and its two streams.
        /// </summary>
        /// <param name="loader">The project loader.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The result.</returns>
        public static Task<RunResult> Run(IProjectLoader loader, params string[] args)
        {
            return RunAsync(loader, CancellationToken.None, args);
        }

        /// <summary>
        /// Runs the tool with a cancellation token and returns its exit code and its two streams.
        /// </summary>
        /// <param name="loader">The project loader.</param>
        /// <param name="cancellationToken">The token that stops the run.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The result.</returns>
        public static async Task<RunResult> RunAsync(IProjectLoader loader, CancellationToken cancellationToken, params string[] args)
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            int exitCode = await AnalyzerCli.RunAsync(args, output, error, loader, cancellationToken).ConfigureAwait(false);
            return new RunResult(exitCode, output.ToString(), error.ToString());
        }
    }

    /// <summary>
    /// The exit code and the two output streams of one run.
    /// </summary>
    internal sealed class RunResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RunResult"/> class.
        /// </summary>
        /// <param name="exitCode">The exit code.</param>
        /// <param name="output">The standard output.</param>
        /// <param name="error">The standard error.</param>
        public RunResult(int exitCode, string output, string error)
        {
            ExitCode = exitCode;
            Output = output;
            Error = error;
        }

        /// <summary>
        /// Gets the exit code.
        /// </summary>
        public int ExitCode { get; }

        /// <summary>
        /// Gets the standard output.
        /// </summary>
        public string Output { get; }

        /// <summary>
        /// Gets the standard error.
        /// </summary>
        public string Error { get; }
    }
}
