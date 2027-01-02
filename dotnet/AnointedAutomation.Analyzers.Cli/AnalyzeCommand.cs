// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// One parsed <c>anointed-analyze</c> invocation. No default is guessed: a missing path is a usage error, not the
    /// current folder, so a mistyped command never sweeps the wrong repository.
    /// </summary>
    internal sealed class AnalyzeCommand
    {
        private const string NoPathError = "No path was given. Name a .sln, .slnx or .csproj to analyze, or use --checklist <file>.";

        /// <summary>
        /// Gets the baseline to compare against, or null.
        /// </summary>
        public string? BaselinePath { get; private set; }

        /// <summary>
        /// Gets the globs whose matching files are skipped, matched against the repo-relative path.
        /// </summary>
        /// <summary>
        /// Gets the checklist allowlist file, or null to use the built-in list.
        /// </summary>
        public string? ChecklistAllowlistPath { get; private set; }

        /// <summary>
        /// Gets the checklist file to validate, or null.
        /// </summary>
        public string? ChecklistPath { get; private set; }

        /// <summary>
        /// Gets the globs whose matching files are skipped, matched against the repo-relative path.
        /// </summary>
        public List<string> Excludes { get; } = new List<string>();

        /// <summary>
        /// Gets where to write the findings as JSON, or null.
        /// </summary>
        public string? JsonPath { get; private set; }

        /// <summary>
        /// Gets the lowest severity to report. A warning also reports errors; an error reports errors only.
        /// </summary>
        public DiagnosticSeverity MinimumSeverity { get; private set; } = DiagnosticSeverity.Warning;

        /// <summary>
        /// Gets the solution, solution filter or project to analyze.
        /// </summary>
        public string Path { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the rule ids to run. Empty means every Anointed rule.
        /// </summary>
        public List<string> RuleIds { get; } = new List<string>();

        /// <summary>
        /// Gets where to write the findings as SARIF 2.1.0, or null.
        /// </summary>
        public string? SarifPath { get; private set; }

        /// <summary>
        /// Gets where to write the current findings as a baseline, or null.
        /// </summary>
        public string? WriteBaselinePath { get; private set; }

        /// <summary>
        /// Parses the arguments.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="command">The parsed command, or null on a usage error.</param>
        /// <param name="error">The usage error, or null on success.</param>
        /// <returns>True when the arguments name a valid run.</returns>
        public static bool TryParse(string[] args, out AnalyzeCommand? command, out string? error)
        {
            command = null;
            error = null;
            if (args == null || args.Length == 0)
            {
                error = NoPathError;
                return false;
            }

            AnalyzeCommand parsed = new AnalyzeCommand();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            string? path = null;
            int index = 0;
            while (index < args.Length)
            {
                if (!TryReadArgument(args, ref index, parsed, ref path, seen, out error))
                {
                    return false;
                }
            }

            if (parsed.ChecklistPath != null)
            {
                if (!string.IsNullOrWhiteSpace(path))
                {
                    error = "A checklist run does not take a solution or project path.";
                    return false;
                }

                command = parsed;
                return true;
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                error = NoPathError;
                return false;
            }

            parsed.Path = path;
            command = parsed;
            return true;
        }

        /// <summary>
        /// Adds a comma-separated rule list, refusing an id the analyzer package does not define.
        /// </summary>
        /// <param name="ruleIds">Where the ids go.</param>
        /// <param name="value">The option value.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when every id is an Anointed rule.</returns>
        private static bool AddRules(List<string> ruleIds, string value, out string? error)
        {
            error = null;
            foreach (string entry in value.Split(','))
            {
                string trimmed = entry.Trim();
                if (trimmed.Length == 0)
                {
                    error = "The option '--rules' holds an empty rule id.";
                    return false;
                }

                string id = trimmed.ToUpperInvariant();
                if (!AnalyzerCatalog.IsRuleId(id))
                {
                    error = "The rule '" + trimmed + "' is not an Anointed rule. The rules are "
                        + string.Join(", ", AnalyzerCatalog.RuleIds) + ".";
                    return false;
                }

                if (!ruleIds.Contains(id))
                {
                    ruleIds.Add(id);
                }
            }

            return true;
        }

        /// <summary>
        /// Decides whether an option takes a value, so an unknown flag is reported as unknown before its missing value.
        /// </summary>
        /// <param name="argument">The argument.</param>
        /// <returns>True for an option the tool defines.</returns>
        private static bool IsKnownOption(string argument)
        {
            string[] known = new[]
            {
                "--baseline",
                "--checklist",
                "--checklist-allowlist",
                "--exclude",
                "--json",
                "--rules",
                "--sarif",
                "--severity",
                "--write-baseline"
            };
            return known.Contains(argument, StringComparer.Ordinal);
        }

        /// <summary>
        /// Adds an exclude glob, refusing an empty glob.
        /// </summary>
        /// <param name="parsed">The command being built.</param>
        /// <param name="value">The option value.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when the glob is not empty.</returns>
        private static bool TryAddExclude(AnalyzeCommand parsed, string value, out string? error)
        {
            error = null;
            if (value.Length == 0)
            {
                error = "The option '--exclude' needs a glob.";
                return false;
            }

            parsed.Excludes.Add(value);
            return true;
        }

        /// <summary>
        /// Applies one option and its value to the command.
        /// </summary>
        /// <param name="parsed">The command being built.</param>
        /// <param name="argument">The option name.</param>
        /// <param name="value">The option value.</param>
        /// <param name="seen">The options seen so far.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when the option and its value are valid.</returns>
        private static bool TryApplyOption(
            AnalyzeCommand parsed,
            string argument,
            string value,
            HashSet<string> seen,
            out string? error)
        {
            error = null;
            if (!string.Equals(argument, "--exclude", StringComparison.Ordinal) && !seen.Add(argument))
            {
                error = "The option '" + argument + "' was given twice.";
                return false;
            }

            if (string.Equals(argument, "--rules", StringComparison.Ordinal))
            {
                return AddRules(parsed.RuleIds, value, out error);
            }

            if (string.Equals(argument, "--severity", StringComparison.Ordinal))
            {
                return TryApplySeverity(parsed, value, out error);
            }

            if (string.Equals(argument, "--exclude", StringComparison.Ordinal))
            {
                return TryAddExclude(parsed, value, out error);
            }

            if (string.Equals(argument, "--checklist", StringComparison.Ordinal))
            {
                parsed.ChecklistPath = value;
                return true;
            }

            if (string.Equals(argument, "--checklist-allowlist", StringComparison.Ordinal))
            {
                parsed.ChecklistAllowlistPath = value;
                return true;
            }

            return TryApplyPath(parsed, argument, value, out error);
        }

        /// <summary>
        /// Applies a path-valued option such as <c>--json</c> to the command.
        /// </summary>
        /// <param name="parsed">The command being built.</param>
        /// <param name="argument">The option name.</param>
        /// <param name="value">The option value.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when the option is a known path option.</returns>
        private static bool TryApplyPath(AnalyzeCommand parsed, string argument, string value, out string? error)
        {
            error = null;
            switch (argument)
            {
                case "--baseline":
                    parsed.BaselinePath = value;
                    return true;
                case "--write-baseline":
                    parsed.WriteBaselinePath = value;
                    return true;
                case "--json":
                    parsed.JsonPath = value;
                    return true;
                case "--sarif":
                    parsed.SarifPath = value;
                    return true;
                default:
                    error = "Unknown option '" + argument + "'.";
                    return false;
            }
        }

        /// <summary>
        /// Parses and applies a severity option.
        /// </summary>
        /// <param name="parsed">The command being built.</param>
        /// <param name="value">The option value.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when the value is warning or error.</returns>
        private static bool TryApplySeverity(AnalyzeCommand parsed, string value, out string? error)
        {
            error = null;
            if (!TryParseSeverity(value, out DiagnosticSeverity severity))
            {
                error = "The severity '" + value + "' is not warning or error.";
                return false;
            }

            parsed.MinimumSeverity = severity;
            return true;
        }

        /// <summary>
        /// Parses a severity name.
        /// </summary>
        /// <param name="value">The name, matched without case.</param>
        /// <param name="severity">The severity.</param>
        /// <returns>True when the name is warning or error.</returns>
        private static bool TryParseSeverity(string value, out DiagnosticSeverity severity)
        {
            if (string.Equals(value, "error", StringComparison.OrdinalIgnoreCase))
            {
                severity = DiagnosticSeverity.Error;
                return true;
            }

            if (string.Equals(value, "warning", StringComparison.OrdinalIgnoreCase))
            {
                severity = DiagnosticSeverity.Warning;
                return true;
            }

            severity = DiagnosticSeverity.Warning;
            return false;
        }

        /// <summary>
        /// Reads one argument: a path or an option with its value.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="index">The current argument index.</param>
        /// <param name="parsed">The command being built.</param>
        /// <param name="path">The path seen so far.</param>
        /// <param name="seen">The options seen so far.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when the argument was valid.</returns>
        private static bool TryReadArgument(
            string[] args,
            ref int index,
            AnalyzeCommand parsed,
            ref string? path,
            HashSet<string> seen,
            out string? error)
        {
            error = null;
            string argument = args[index];
            if (argument.Length == 0)
            {
                error = "An empty argument was given.";
                return false;
            }

            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                if (!TrySetPath(ref path, argument, out error))
                {
                    return false;
                }

                index++;
                return true;
            }

            if (!IsKnownOption(argument))
            {
                error = "Unknown option '" + argument + "'.";
                return false;
            }

            if (index + 1 >= args.Length)
            {
                error = "The option '" + argument + "' needs a value.";
                return false;
            }

            string value = args[index + 1];
            index += 2;
            return TryApplyOption(parsed, argument, value, seen, out error);
        }

        /// <summary>
        /// Sets the one path the command names, refusing a second path.
        /// </summary>
        /// <param name="path">The path seen so far.</param>
        /// <param name="argument">The path argument.</param>
        /// <param name="error">The usage error, or null.</param>
        /// <returns>True when this is the first path.</returns>
        private static bool TrySetPath(ref string? path, string argument, out string? error)
        {
            error = null;
            if (path != null)
            {
                error = "More than one path was given ('" + path + "' and '" + argument + "'). Name one solution or project.";
                return false;
            }

            path = argument;
            return true;
        }
    }
}
