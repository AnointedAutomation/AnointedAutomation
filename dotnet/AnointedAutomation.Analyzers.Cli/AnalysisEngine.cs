// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Runs the selected rules over every loaded project and keeps the findings a receipt can act on: no generated
    /// code, no excluded file and nothing below the requested severity.
    /// </summary>
    internal static class AnalysisEngine
    {
        /// <summary>
        /// The default time one project may take before it is logged and skipped.
        /// </summary>
        public static readonly TimeSpan DefaultProjectTimeout = TimeSpan.FromMinutes(2);

        /// <summary>
        /// Runs the rules.
        /// </summary>
        /// <param name="projects">The loaded projects.</param>
        /// <param name="analyzers">The selected analyzers.</param>
        /// <param name="excludes">The exclude globs.</param>
        /// <param name="root">The repository root the relative paths are counted from.</param>
        /// <param name="minimumSeverity">The lowest severity to keep.</param>
        /// <param name="projectTimeout">How long one project may take to analyze.</param>
        /// <param name="failures">Where a project that could not be analyzed goes.</param>
        /// <param name="cancellationToken">The token that stops the run.</param>
        /// <returns>The findings, sorted by rule, path, line and column.</returns>
        public static async Task<List<Finding>> RunAsync(
            IReadOnlyList<LoadedProject> projects,
            ImmutableArray<DiagnosticAnalyzer> analyzers,
            IReadOnlyList<GlobPattern> excludes,
            string root,
            DiagnosticSeverity minimumSeverity,
            TimeSpan projectTimeout,
            List<string> failures,
            CancellationToken cancellationToken)
        {
            List<Finding> findings = new List<Finding>();
            foreach (LoadedProject project in projects)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    timeout.CancelAfter(projectTimeout);
                    try
                    {
                        findings.AddRange(
                            await AnalyzeAsync(project, analyzers, excludes, root, minimumSeverity, timeout.Token)
                                .ConfigureAwait(false));
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        LogMessage.Warning(
                            "anointed-analyze: the project '" + project.Name + "' timed out while being analyzed; skipped.");
                        failures.Add(project.Name + ": the project timed out while being analyzed.");
                    }
                    catch (InvalidOperationException ex)
                    {
                        LogMessage.Warning(
                            "anointed-analyze: the project '" + project.Name + "' could not be analyzed.",
                            ex);
                        RecordAnalysisFailure(project, ex, failures);
                    }
                    catch (ArgumentException ex)
                    {
                        LogMessage.Warning(
                            "anointed-analyze: the project '" + project.Name + "' could not be analyzed.",
                            ex);
                        RecordAnalysisFailure(project, ex, failures);
                    }
                }
            }

            findings.Sort(Compare);
            return findings;
        }

        /// <summary>
        /// Turns an absolute file path into a repo-relative path with forward slashes.
        /// </summary>
        /// <param name="root">The repository root.</param>
        /// <param name="filePath">The file path.</param>
        /// <returns>The relative path, or the file path when it sits outside the root.</returns>
        public static string ToRelativePath(string root, string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return string.Empty;
            }

            string relative = filePath;
            if (!string.IsNullOrEmpty(root))
            {
                relative = Path.GetRelativePath(root, filePath);
            }

            return relative.Replace('\\', '/');
        }

        /// <summary>
        /// Runs the rules over one project.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <param name="analyzers">The selected analyzers.</param>
        /// <param name="excludes">The exclude globs.</param>
        /// <param name="root">The repository root.</param>
        /// <param name="minimumSeverity">The lowest severity to keep.</param>
        /// <param name="cancellationToken">The token that stops the analysis.</param>
        /// <returns>The findings of the project.</returns>
        private static async Task<List<Finding>> AnalyzeAsync(
            LoadedProject project,
            ImmutableArray<DiagnosticAnalyzer> analyzers,
            IReadOnlyList<GlobPattern> excludes,
            string root,
            DiagnosticSeverity minimumSeverity,
            CancellationToken cancellationToken)
        {
            List<Finding> findings = new List<Finding>();
            if (analyzers.Length == 0)
            {
                return findings;
            }

            AnalyzerOptions options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty, project.Options);
            CompilationWithAnalyzersOptions analyzerOptions = new CompilationWithAnalyzersOptions(
                options,
                onAnalyzerException: null,
                concurrentAnalysis: true,
                logAnalyzerExecutionTime: false);
            CompilationWithAnalyzers withAnalyzers =
                project.Compilation.WithAnalyzers(analyzers, analyzerOptions);
            ImmutableArray<Diagnostic> diagnostics =
                await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken).ConfigureAwait(false);
            foreach (Diagnostic diagnostic in diagnostics)
            {
                Finding? finding = ToFinding(diagnostic, root, project.Options);
                if (finding == null)
                {
                    continue;
                }

                if (finding.severity < minimumSeverity)
                {
                    continue;
                }

                if (IsExcluded(finding.Path, excludes))
                {
                    continue;
                }

                findings.Add(finding);
            }

            return findings;
        }

        /// <summary>
        /// Orders findings by rule, then path, then line, then column, then message, so two runs of the same code write
        /// the same files.
        /// </summary>
        /// <param name="left">The first finding.</param>
        /// <param name="right">The second finding.</param>
        /// <returns>The comparison.</returns>
        private static int Compare(Finding left, Finding right)
        {
            int result = string.CompareOrdinal(left.RuleId, right.RuleId);
            if (result != 0)
            {
                return result;
            }

            result = string.CompareOrdinal(left.Path, right.Path);
            if (result != 0)
            {
                return result;
            }

            result = left.line.CompareTo(right.line);
            if (result != 0)
            {
                return result;
            }

            result = left.column.CompareTo(right.column);
            if (result != 0)
            {
                return result;
            }

            return string.CompareOrdinal(left.Message, right.Message);
        }

        /// <summary>
        /// Decides whether a repo-relative path matches an exclude glob.
        /// </summary>
        /// <param name="relativePath">The path.</param>
        /// <param name="excludes">The globs.</param>
        /// <returns>True when at least one glob matches.</returns>
        private static bool IsExcluded(string relativePath, IReadOnlyList<GlobPattern> excludes)
        {
            if (relativePath.Length == 0)
            {
                return false;
            }

            return excludes.Any(exclude => exclude.IsMatch(relativePath));
        }

        /// <summary>
        /// Records a project that the rules could not analyze so the caller can report it. Cancellation is not handled
        /// here; it is rethrown by its own catch.
        /// </summary>
        /// <param name="project">The project that could not be analyzed.</param>
        /// <param name="ex">The exception the analysis threw.</param>
        /// <param name="failures">Where the project's failure goes.</param>
        private static void RecordAnalysisFailure(LoadedProject project, Exception ex, List<string> failures)
        {
            failures.Add(project.Name + ": " + ex.Message);
        }

        /// <summary>
        /// Turns a diagnostic into a finding, dropping the ones no one can act on: generated code and anything that is
        /// not a source rule hit with a path.
        /// </summary>
        /// <param name="diagnostic">The diagnostic.</param>
        /// <param name="root">The repository root.</param>
        /// <param name="options">The project options, which decide a configured severity.</param>
        /// <returns>The finding, or null when the diagnostic is dropped.</returns>
        private static Finding? ToFinding(Diagnostic diagnostic, string root, AnalyzerConfigOptionsProvider options)
        {
            Location location = diagnostic.Location;
            SyntaxTree? tree = location.SourceTree;
            string path = string.Empty;
            int line = 0;
            int column = 0;
            DiagnosticSeverity severity = diagnostic.Severity;
            if (tree != null)
            {
                if (GeneratedCode.IsGenerated(tree))
                {
                    return null;
                }

                path = ToRelativePath(root, tree.FilePath);
                FileLinePositionSpan span = location.GetLineSpan();
                line = span.StartLinePosition.Line + 1;
                column = span.StartLinePosition.Character + 1;
                if (!TryApplyConfiguredSeverity(options, tree, diagnostic.Id, diagnostic.Severity, out severity))
                {
                    return null;
                }
            }

            return new Finding
            {
                RuleId = diagnostic.Id,
                Path = path,
                Message = diagnostic.GetMessage(),
                line = line,
                column = column,
                severity = severity
            };
        }

        /// <summary>
        /// Applies a <c>dotnet_diagnostic.*.severity</c> entry from the project's .editorconfig to a finding, so the
        /// tool reports what a build would report instead of the descriptor default.
        /// </summary>
        /// <param name="options">The project options.</param>
        /// <param name="tree">The tree the finding sits in.</param>
        /// <param name="id">The diagnostic id.</param>
        /// <param name="fallback">The severity the analyzer reported.</param>
        /// <param name="severity">The severity to use.</param>
        /// <returns>False when the configuration suppresses the finding.</returns>
        private static bool TryApplyConfiguredSeverity(
            AnalyzerConfigOptionsProvider options,
            SyntaxTree tree,
            string id,
            DiagnosticSeverity fallback,
            out DiagnosticSeverity severity)
        {
            severity = fallback;
            ProjectOptionsProvider? projectOptions = options as ProjectOptionsProvider;
            if (projectOptions == null)
            {
                return true;
            }

            ReportDiagnostic? configured = projectOptions.SeverityFor(tree.FilePath, id);
            if (configured == null)
            {
                return true;
            }

            switch (configured.Value)
            {
                case ReportDiagnostic.Error:
                    severity = DiagnosticSeverity.Error;
                    return true;
                case ReportDiagnostic.Warn:
                    severity = DiagnosticSeverity.Warning;
                    return true;
                case ReportDiagnostic.Info:
                    severity = DiagnosticSeverity.Info;
                    return true;
                case ReportDiagnostic.Default:
                    return true;
                default:
                    return false;
            }
        }
    }
}
