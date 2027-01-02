// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

using static AnointedAutomation.Analyzers.AnalyzerPropertyKeys;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Reads the analyzer options from .editorconfig as typed values.
    /// </summary>
    /// <remarks>
    /// The reader holds no defaults of its own: every rule passes the default it declares, so an unset key and a
    /// malformed key never look the same. A value that cannot be read is not ignored; it is recorded as an
    /// <see cref="DiagnosticIds.InvalidOption"/> error ("Invalid analyzer option &lt;key&gt;: &lt;value&gt;") that the
    /// rule reports, and the rule keeps its default.
    /// </remarks>
    public sealed class AnalyzerOptionsReader
    {
        // A semicolon starts a comment in an .editorconfig value, so a comma is the separator that survives there.
        private static readonly char[] ListSeparators = { ';', ',' };
        private readonly List<Diagnostic> diagnostics = new List<Diagnostic>();

        private readonly AnalyzerConfigOptionsProvider optionsProvider;
        private readonly HashSet<string> reportedKeys = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Initializes a new instance of the <see cref="AnalyzerOptionsReader"/> class for one compilation.
        /// </summary>
        /// <param name="analyzerOptions">The options the analyzer was started with.</param>
        /// <exception cref="ArgumentNullException"><paramref name="analyzerOptions"/> is null.</exception>
        public AnalyzerOptionsReader(AnalyzerOptions analyzerOptions)
        {
            if (analyzerOptions == null)
            {
                throw new ArgumentNullException(nameof(analyzerOptions));
            }

            optionsProvider = analyzerOptions.AnalyzerConfigOptionsProvider;
        }

        /// <summary>
        /// Gets the errors for options that could not be read, one per key. Report them once per compilation.
        /// </summary>
        public IReadOnlyList<Diagnostic> Diagnostics => diagnostics;

        /// <summary>
        /// Reads a boolean option.
        /// </summary>
        /// <param name="tree">The tree whose .editorconfig section applies.</param>
        /// <param name="key">The option key.</param>
        /// <param name="defaultValue">The value the rule declares for an unset key.</param>
        /// <returns>The configured value, or <paramref name="defaultValue"/> when the key is unset or unreadable.</returns>
        public bool GetBool(SyntaxTree tree, string key, bool defaultValue)
        {
            if (!TryGetValue(tree, key, out string configured))
            {
                return defaultValue;
            }

            if (bool.TryParse(configured, out bool value))
            {
                return value;
            }

            ReportInvalidValue(key, configured);
            return defaultValue;
        }

        /// <summary>
        /// Reads a build property from the global analyzer options as a boolean.
        /// </summary>
        /// <param name="key">The global option key, usually a <c>build_property.</c> key.</param>
        /// <param name="defaultValue">The value the rule declares for an unset key.</param>
        /// <returns>
        /// The configured value, or <paramref name="defaultValue"/> when the key is unset or unreadable. An
        /// unreadable value is reported as <see cref="DiagnosticIds.InvalidOption"/> and falls back to
        /// <paramref name="defaultValue"/>.
        /// </returns>
        public bool GetGlobalBool(string key, bool defaultValue)
        {
            if (!optionsProvider.GlobalOptions.TryGetValue(key, out string? configured) || configured == null)
            {
                return defaultValue;
            }

            if (bool.TryParse(configured, out bool value))
            {
                return value;
            }

            ReportInvalidValue(key, configured);
            return defaultValue;
        }

        /// <summary>
        /// Reads an option whose value is the name of an enum member, matched case-insensitively.
        /// </summary>
        /// <typeparam name="TEnum">The enum type the value names a member of.</typeparam>
        /// <param name="tree">The tree whose .editorconfig section applies.</param>
        /// <param name="key">The option key.</param>
        /// <param name="defaultValue">The value the rule declares for an unset key.</param>
        /// <returns>
        /// The named member, or <paramref name="defaultValue"/> when the key is unset or names no member. A number is
        /// not a member name: <c>1</c> is malformed, so a typo cannot silently select a member by position.
        /// </returns>
        public TEnum GetEnum<TEnum>(SyntaxTree tree, string key, TEnum defaultValue)
            where TEnum : struct, Enum
        {
            if (!TryGetValue(tree, key, out string configured))
            {
                return defaultValue;
            }

            string? name = Enum.GetNames(typeof(TEnum))
                .FirstOrDefault(candidate => string.Equals(candidate, configured, StringComparison.OrdinalIgnoreCase));
            if (name != null)
            {
                return (TEnum)Enum.Parse(typeof(TEnum), name);
            }

            ReportInvalidValue(key, configured);
            return defaultValue;
        }

        /// <summary>
        /// Reads a whole-number option inside a declared range.
        /// </summary>
        /// <param name="tree">The tree whose .editorconfig section applies.</param>
        /// <param name="key">The option key.</param>
        /// <param name="defaultValue">The value the rule declares for an unset key.</param>
        /// <param name="range">The smallest and largest accepted values.</param>
        /// <returns>The configured value, or <paramref name="defaultValue"/> when the key is unset, unreadable or out of range.</returns>
        public int GetInt(SyntaxTree tree, string key, int defaultValue, (int Minimum, int Maximum) range)
        {
            if (!TryGetValue(tree, key, out string configured))
            {
                return defaultValue;
            }

            if (int.TryParse(configured, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                && value >= range.Minimum
                && value <= range.Maximum)
            {
                return value;
            }

            ReportInvalidValue(key, configured);
            return defaultValue;
        }

        /// <summary>
        /// Reads a list option: a <c>;</c> or <c>,</c> separated value with each entry trimmed and empty entries
        /// dropped. A semicolon starts a comment in an <c>.editorconfig</c> value, so a comma is the separator that
        /// carries more than one entry there.
        /// </summary>
        /// <param name="tree">The tree whose .editorconfig section applies.</param>
        /// <param name="key">The option key.</param>
        /// <returns>The entries, or an empty list when the key is unset.</returns>
        public ImmutableArray<string> GetStringList(SyntaxTree tree, string key)
        {
            if (!TryGetValue(tree, key, out string configured))
            {
                return ImmutableArray<string>.Empty;
            }

            ImmutableArray<string>.Builder values = ImmutableArray.CreateBuilder<string>();
            foreach (string entry in configured.Split(ListSeparators, StringSplitOptions.None))
            {
                string trimmed = entry.Trim();
                if (trimmed.Length > 0)
                {
                    values.Add(trimmed);
                }
            }

            return values.ToImmutable();
        }

        /// <summary>
        /// Decides whether a compilation is a test project, so a rule can stay quiet in test code.
        /// </summary>
        /// <param name="analyzerOptions">The options the analyzer was started with.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <returns>
        /// True when <c>build_property.IsTestProject</c> is <c>true</c> (exposed by this package's
        /// <c>build/AnointedAutomation.Analyzers.props</c>) or the assembly name ends with <c>.Tests</c> or
        /// <c>.Test</c>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="analyzerOptions"/> or <paramref name="compilation"/> is null.
        /// </exception>
        public static bool IsTestProject(AnalyzerOptions analyzerOptions, Compilation compilation)
        {
            if (analyzerOptions == null)
            {
                throw new ArgumentNullException(nameof(analyzerOptions));
            }

            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            if (analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(IsTestProjectKey, out string? configured)
                && configured != null
                && bool.TryParse(configured, out bool fromBuild)
                && fromBuild)
            {
                return true;
            }

            string? assemblyName = compilation.AssemblyName;
            if (assemblyName == null)
            {
                return false;
            }

            return assemblyName.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase)
                || assemblyName.EndsWith(".Test", StringComparison.OrdinalIgnoreCase);
        }

        private void ReportInvalidValue(string key, string configured)
        {
            if (!reportedKeys.Add(key))
            {
                return;
            }

            // The value lives in .editorconfig, not in source, so the error has no source location.
            diagnostics.Add(Diagnostic.Create(AnalyzerDiagnostics.InvalidOption, Location.None, key, configured));
        }

        private bool TryGetValue(SyntaxTree tree, string key, out string configured)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (optionsProvider.GetOptions(tree).TryGetValue(key, out string? value) && value != null)
            {
                configured = value;
                return true;
            }

            configured = string.Empty;
            return false;
        }
    }
}
