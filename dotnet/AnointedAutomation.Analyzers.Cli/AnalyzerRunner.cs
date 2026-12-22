// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using MSBuildWorkspace = Microsoft.CodeAnalysis.MSBuild.MSBuildWorkspace;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Loads a solution or project with MSBuildWorkspace, instantiates the analyzers by reflection over the
    /// AnointedAutomation.Analyzers assembly, and collects the findings after the CLI's filters. MSBuild is located
    /// and registered before any MSBuild type is loaded.
    /// </summary>
    internal static class AnalyzerRunner
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Runs the rules. The caller decides the exit code from the result.
        /// </summary>
        /// <param name="command">The parsed command.</param>
        /// <param name="cancellationToken">Cancels the workspace load, the compilation and the analyzer run.</param>
        /// <returns>The result, including the skipped projects and the load error when the solution or project could not be opened.</returns>
        public static async Task<AnalyzeResult> RunAsync(AnalyzeCommand command, CancellationToken cancellationToken)
        {
            EnsureLocator();
            return await RunCoreAsync(command, cancellationToken);
        }

        /// <summary>
        /// Whether the finding's repo-relative path matches an exclude glob.
        /// </summary>
        internal static bool IsExcluded(string path, IReadOnlyList<string> patterns)
        {
            return patterns.Any(pattern => MatchesGlob(path, pattern));
        }

        /// <summary>
        /// Whether the rule is selected. With no --rules the tool runs AA0001 to AA0007 and reports AA9000 when an
        /// analyzer option is malformed; with --rules only the listed ids run.
        /// </summary>
        internal static bool IsSelected(string ruleId, IReadOnlyList<string> rules)
        {
            if (rules.Count == 0)
            {
                return string.Equals(ruleId, "AA9000", StringComparison.Ordinal) || AnalyzeCommand.KnownRules.Contains(ruleId);
            }

            return rules.Contains(ruleId);
        }

        /// <summary>
        /// Whether the finding is at or above the requested severity. Error-only hides warnings; warning includes both.
        /// </summary>
        internal static bool IsSeverity(string severity, string reportSeverity)
        {
            if (string.Equals(reportSeverity, "error", StringComparison.Ordinal))
            {
                return string.Equals(severity, "error", StringComparison.Ordinal);
            }

            return string.Equals(severity, "warning", StringComparison.Ordinal)
                || string.Equals(severity, "error", StringComparison.Ordinal);
        }

        /// <summary>
        /// Matches a glob against a repo-relative path. A glob without a slash matches the file name; * stays within
        /// a segment, ? is one character and ** crosses segments (and a leading **/ also matches the root).
        /// </summary>
        internal static bool MatchesGlob(string path, string pattern)
        {
            if (pattern.IndexOf('/') < 0)
            {
                return Regex.IsMatch(Path.GetFileName(path), "^" + TranslateGlob(pattern) + "$", RegexOptions.None, RegexTimeout);
            }

            return Regex.IsMatch(path, "^" + TranslateGlob(pattern) + "$", RegexOptions.None, RegexTimeout);
        }

        /// <summary>
        /// Converts a path to a forward-slash path relative to the base directory.
        /// </summary>
        internal static string RelativePath(string path, string baseDirectory)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            string relative = Path.GetRelativePath(baseDirectory, Path.GetFullPath(path));
            return relative.Replace('\\', '/');
        }

        private static void AddSkippedProject(Project project, string baseDirectory, Exception? loadError, AnalyzeResult result)
        {
            string? projectFilePath = project.FilePath;
            if (projectFilePath == null)
            {
                result.SkippedProjects.Add(new SkippedProject
                {
                    Path = project.Name,
                    Message = "MSBuild did not provide a file path for the project."
                });
                return;
            }
            string message = loadError != null ? loadError.Message : "MSBuild did not produce a compilation for the project.";
            result.SkippedProjects.Add(new SkippedProject
            {
                Path = RelativePath(projectFilePath, baseDirectory),
                Message = message
            });
        }

        private static async Task AnalyzeProjectAsync(
            Project project,
            AnalyzeCommand command,
            AnalyzeResult result,
            string baseDirectory,
            CancellationToken cancellationToken)
        {
            Compilation? compilation = null;
            Exception? loadError = null;
            try
            {
                compilation = await project.GetCompilationAsync(cancellationToken);
            }
            catch (Exception ex) when (IsLoadFailure(ex))
            {
                string projectName = project.FilePath is string projectPath ? projectPath : project.Name;
                await Console.Error.WriteLineAsync(LogFailure("Could not compile '" + projectName + "'.", ex));
                loadError = ex;
            }

            if (compilation == null)
            {
                AddSkippedProject(project, baseDirectory, loadError, result);
                return;
            }

            result.LoadedProjectCount++;
            IReadOnlyList<DiagnosticAnalyzer> analyzers = CreateAnalyzers();
            CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers(analyzers.ToImmutableArray());
            ImmutableArray<Diagnostic> diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
            CollectFindings(diagnostics, command, result, baseDirectory);
        }

        private static void AppendStar(StringBuilder regex, string pattern, ref int index)
        {
            if (index + 1 < pattern.Length && pattern[index + 1] == '*')
            {
                index += 2;
                if (index < pattern.Length && pattern[index] == '/')
                {
                    index++;
                    regex.Append("(?:.*/)?");
                }
                else
                {
                    regex.Append(".*");
                }
                return;
            }
            index++;
            regex.Append("[^/]*");
        }

        private static void CollectFindings(
            ImmutableArray<Diagnostic> diagnostics,
            AnalyzeCommand command,
            AnalyzeResult result,
            string baseDirectory)
        {
            foreach (Diagnostic diagnostic in diagnostics)
            {
                Finding? finding = CreateFinding(diagnostic, baseDirectory);
                if (finding == null)
                {
                    continue;
                }
                if (!IsSelected(finding.RuleId, command.Rules))
                {
                    continue;
                }
                if (!IsSeverity(finding.Severity, command.Severity))
                {
                    continue;
                }
                if (IsExcluded(finding.Path, command.ExcludePatterns))
                {
                    continue;
                }
                result.Findings.Add(finding);
            }
        }

        /// <summary>
        /// Instantiates every diagnostic analyzer in the AnointedAutomation.Analyzers assembly.
        /// </summary>
        /// <returns>The analyzer instances for one compilation.</returns>
        private static IReadOnlyList<DiagnosticAnalyzer> CreateAnalyzers()
        {
            Assembly assembly = typeof(CatchMustLogAnalyzer).Assembly;
            List<Type> types = assembly.GetTypes()
                .Where(type => typeof(DiagnosticAnalyzer).IsAssignableFrom(type) && !type.IsAbstract && !type.IsInterface)
                .ToList();
            List<DiagnosticAnalyzer> analyzers = new List<DiagnosticAnalyzer>(types.Count);
            foreach (Type type in types)
            {
                object? instance = Activator.CreateInstance(type);
                if (instance is DiagnosticAnalyzer analyzer)
                {
                    analyzers.Add(analyzer);
                }
            }

            return analyzers;
        }

        /// <summary>
        /// Converts a diagnostic to a finding, or null when it is generated code.
        /// </summary>
        private static Finding? CreateFinding(Diagnostic diagnostic, string baseDirectory)
        {
            if (IsGenerated(diagnostic))
            {
                return null;
            }

            Location location = diagnostic.Location;
            string path = string.Empty;
            int line = 0;
            int column = 0;
            if (location.IsInSource)
            {
                FileLinePositionSpan span = location.GetLineSpan();
                string? filePath = span.Path;
                if (filePath == null)
                {
                    return null;
                }

                path = filePath;
                LinePosition position = span.StartLinePosition;
                line = position.Line + 1;
                column = position.Character + 1;
            }

            return new Finding
            {
                RuleId = diagnostic.Id,
                Severity = diagnostic.Severity.ToString().ToLowerInvariant(),
                Path = string.IsNullOrEmpty(path) ? string.Empty : RelativePath(path, baseDirectory),
                Line = line,
                Column = column,
                Message = diagnostic.GetMessage()
            };
        }

        /// <summary>
        /// Registers the SDK's MSBuild before any MSBuild type loads. A separate method keeps the locator call ahead
        /// of the workspace types when this method is JITted.
        /// </summary>
        private static void EnsureLocator()
        {
            if (MSBuildLocator.IsRegistered)
            {
                return;
            }

            MSBuildLocator.RegisterDefaults();
        }

        private static string ExtractWorkspacePath(string message)
        {
            int start = message.IndexOf("'", StringComparison.Ordinal);
            if (start >= 0)
            {
                int end = message.IndexOf("'", start + 1, StringComparison.Ordinal);
                if (end > start + 1)
                {
                    return message.Substring(start + 1, end - start - 1);
                }
            }
            return "MSBuild";
        }

        private static void HandleWorkspaceDiagnostic(WorkspaceDiagnostic diagnostic, AnalyzeResult result)
        {
            if (diagnostic.Kind != WorkspaceDiagnosticKind.Failure)
            {
                return;
            }
            string path = ExtractWorkspacePath(diagnostic.Message);
            result.SkippedProjects.Add(new SkippedProject
            {
                Path = path,
                Message = diagnostic.Message
            });
        }

        /// <summary>
        /// Whether the diagnostic is in generated code. The analyzers already skip generated code; this keeps the
        /// CLI honest when a future rule does not.
        /// </summary>
        private static bool IsGenerated(Diagnostic diagnostic)
        {
            Location location = diagnostic.Location;
            if (!location.IsInSource)
            {
                return false;
            }

            FileLinePositionSpan span = location.GetLineSpan();
            string? path = span.Path;
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            string lower = path.ToLowerInvariant();
            return lower.EndsWith(".g.cs", StringComparison.Ordinal)
                || lower.EndsWith(".g.i.cs", StringComparison.Ordinal)
                || lower.EndsWith(".designer.cs", StringComparison.Ordinal)
                || lower.EndsWith(".generated.cs", StringComparison.Ordinal);
        }

        private static bool IsLoadFailure(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is ArgumentException
                || ex is InvalidOperationException
                || ex is NotSupportedException;
        }

        private static async Task<Solution?> LoadSolutionAsync(
            MSBuildWorkspace workspace,
            string fullPath,
            AnalyzeResult result,
            CancellationToken cancellationToken)
        {
            try
            {
                if (string.Equals(Path.GetExtension(fullPath), ".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    Project project = await workspace.OpenProjectAsync(fullPath, null, cancellationToken);
                    return project.Solution;
                }
                return await workspace.OpenSolutionAsync(fullPath, null, cancellationToken);
            }
            catch (Exception ex) when (IsLoadFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("Could not load '" + fullPath + "'.", ex));
                result.LoadError = ex.Message;
                return null;
            }
        }

        /// <summary>
        /// Formats a caught failure for standard error.
        /// </summary>
        /// <param name="message">The operation that failed.</param>
        /// <param name="exception">The caught exception.</param>
        /// <returns>The message and the exception text.</returns>
        private static string LogFailure(string message, Exception exception)
        {
            return message + Environment.NewLine + exception;
        }

        /// <summary>
        /// The load, project walk and analyzer execution.
        /// </summary>
        private static async Task<AnalyzeResult> RunCoreAsync(AnalyzeCommand command, CancellationToken cancellationToken)
        {
            string fullPath = Path.GetFullPath(command.Path);
            string? directory = Path.GetDirectoryName(fullPath);
            if (directory == null)
            {
                throw new InvalidOperationException("Could not determine the directory of '" + command.Path + "'.");
            }
            string baseDirectory = Path.GetFullPath(directory);
            AnalyzeResult result = new AnalyzeResult();

            using (MSBuildWorkspace workspace = MSBuildWorkspace.Create())
            {
                workspace.RegisterWorkspaceFailedHandler(args => HandleWorkspaceDiagnostic(args.Diagnostic, result));
                Solution? solution = await LoadSolutionAsync(workspace, fullPath, result, cancellationToken);
                if (solution == null)
                {
                    return result;
                }

                List<Project> projects = solution.Projects
                    .Where(project => string.Equals(project.Language, LanguageNames.CSharp, StringComparison.Ordinal))
                    .ToList();
                result.TotalProjectCount = projects.Count;

                if (projects.Count == 0)
                {
                    result.LoadError = "The solution or project contains no C# project.";
                    return result;
                }

                foreach (Project project in projects)
                {
                    string projectPath = project.FilePath is string path ? path : project.Name;
                    if (result.SkippedProjects.Any(skipped => string.Equals(skipped.Path, projectPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }
                    await AnalyzeProjectAsync(project, command, result, baseDirectory, cancellationToken);
                }
            }

            result.AllProjectsLoaded = result.LoadedProjectCount == result.TotalProjectCount;
            return result;
        }

        /// <summary>
        /// Translates a glob to an anchored regular expression.
        /// </summary>
        private static string TranslateGlob(string pattern)
        {
            StringBuilder regex = new StringBuilder();
            int index = 0;
            while (index < pattern.Length)
            {
                char character = pattern[index];
                if (character != '*')
                {
                    if (character == '?')
                    {
                        regex.Append("[^/]");
                    }
                    else
                    {
                        regex.Append(Regex.Escape(character.ToString()));
                    }
                    index++;
                    continue;
                }
                AppendStar(regex, pattern, ref index);
            }

            return regex.ToString();
        }    }
}
