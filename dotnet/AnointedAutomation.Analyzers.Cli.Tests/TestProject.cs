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
        private readonly List<(string Path, string Source)> files = new List<(string Path, string Source)>();
        private readonly string root;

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
                AnointedAutomation.Logging.LogMessage.Warning(
                    "TestProject.Dispose: the temp folder '" + root + "' could not be deleted.",
                    ex);
            }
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
}
