// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The analyzer options of one loaded project: every .editorconfig document MSBuild resolved for it, the
    /// <c>dotnet_diagnostic.*.severity</c> overrides, and the build properties the rules read. Without this a sweep
    /// would ignore the repository's own settings and disagree with the same rules in a build.
    /// </summary>
    internal sealed class ProjectOptionsProvider : AnalyzerConfigOptionsProvider
    {
        private readonly Dictionary<string, string> buildProperties;
        private readonly ConcurrentDictionary<string, AnalyzerConfigOptions> cache =
            new ConcurrentDictionary<string, AnalyzerConfigOptions>(StringComparer.Ordinal);

        private readonly AnalyzerConfigOptions globalOptions;
        private readonly AnalyzerConfigSet? set;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectOptionsProvider"/> class.
        /// </summary>
        /// <param name="buildProperties">The build properties, keyed like <c>build_property.IsTestProject</c>.</param>
        /// <param name="set">The project's .editorconfig documents, or null when it has none.</param>
        public ProjectOptionsProvider(Dictionary<string, string> buildProperties, AnalyzerConfigSet? set)
        {
            this.buildProperties = buildProperties;
            this.set = set;
            Dictionary<string, string> global = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (set != null)
            {
                foreach (KeyValuePair<string, string> entry in set.GlobalConfigOptions.AnalyzerOptions)
                {
                    global[entry.Key] = entry.Value;
                }
            }

            foreach (KeyValuePair<string, string> entry in buildProperties)
            {
                global[entry.Key] = entry.Value;
            }

            globalOptions = new MapOptions(global);
        }

        /// <summary>
        /// Gets the global options: the .globalconfig values and the build properties.
        /// </summary>
        public override AnalyzerConfigOptions GlobalOptions => globalOptions;

        /// <summary>
        /// Gets the options of a source file.
        /// </summary>
        /// <param name="tree">The tree.</param>
        /// <returns>The options of the tree's path.</returns>
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
        {
            return ForPath(tree.FilePath);
        }

        /// <summary>
        /// Gets the options of a non-source file.
        /// </summary>
        /// <param name="textFile">The file.</param>
        /// <returns>The options of the file's path.</returns>
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
        {
            return ForPath(textFile.Path);
        }

        /// <summary>
        /// Reads the severity an .editorconfig entry gives a diagnostic id, so
        /// <c>dotnet_diagnostic.AA0007.severity = error</c> changes the finding the tool reports.
        /// </summary>
        /// <param name="path">The file path, or null.</param>
        /// <param name="id">The diagnostic id.</param>
        /// <returns>The configured severity, or null when the file configures none.</returns>
        public ReportDiagnostic? SeverityFor(string? path, string id)
        {
            if (set == null)
            {
                return null;
            }

            AnalyzerConfigOptionsResult result = OptionsFor(path);
            if (result.TreeOptions.TryGetValue(id, out ReportDiagnostic severity))
            {
                return severity;
            }

            if (set.GlobalConfigOptions.TreeOptions.TryGetValue(id, out ReportDiagnostic globalSeverity))
            {
                return globalSeverity;
            }

            return null;
        }

        /// <summary>
        /// Builds the merged options of one path once and keeps them, because a file is parsed for every rule.
        /// </summary>
        /// <param name="path">The file path, or null.</param>
        /// <returns>The options.</returns>
        private AnalyzerConfigOptions ForPath(string? path)
        {
            string key = string.Empty;
            if (path != null)
            {
                key = path;
            }

            return cache.GetOrAdd(key, current => new MapOptions(Merged(current)));
        }

        /// <summary>
        /// Merges the build properties with the values the .editorconfig documents give a path.
        /// </summary>
        /// <param name="path">The file path, or an empty string.</param>
        /// <returns>The merged values.</returns>
        private Dictionary<string, string> Merged(string path)
        {
            Dictionary<string, string> merged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (set != null && path.Length > 0)
            {
                foreach (KeyValuePair<string, string> entry in OptionsFor(path).AnalyzerOptions)
                {
                    merged[entry.Key] = entry.Value;
                }
            }

            foreach (KeyValuePair<string, string> entry in buildProperties)
            {
                merged[entry.Key] = entry.Value;
            }

            return merged;
        }

        /// <summary>
        /// Reads the options result of a path, or the global one when there is no path or no .editorconfig.
        /// </summary>
        /// <param name="path">The file path, or null.</param>
        /// <returns>The options result.</returns>
        private AnalyzerConfigOptionsResult OptionsFor(string? path)
        {
            if (set != null && !string.IsNullOrEmpty(path))
            {
                return set.GetOptionsForSourcePath(path);
            }

            if (set != null)
            {
                return set.GlobalConfigOptions;
            }

            return default;
        }

        /// <summary>
        /// A read-only option set over a dictionary, with the case-insensitive keys .editorconfig uses.
        /// </summary>
        private sealed class MapOptions : AnalyzerConfigOptions
        {
            private readonly Dictionary<string, string> values;

            /// <summary>
            /// Initializes a new instance of the <see cref="MapOptions"/> class.
            /// </summary>
            /// <param name="values">The values to expose.</param>
            public MapOptions(Dictionary<string, string> values)
            {
                this.values = values;
            }

            /// <summary>
            /// Reads one option.
            /// </summary>
            /// <param name="key">The option key.</param>
            /// <param name="value">The value, or null.</param>
            /// <returns>True when the key is set.</returns>
            public override bool TryGetValue(string key, out string value)
            {
                return values.TryGetValue(key, out value!);
            }
        }
    }
}
