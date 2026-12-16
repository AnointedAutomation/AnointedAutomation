// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// One parsed <c>anointed-analyze</c> invocation. The path is required and there are no defaults for it: a run
    /// without a path is a usage error, never a guess at the checkout.
    /// </summary>
    internal sealed class AnalyzeCommand
    {
        /// <summary>
        /// The rule ids the tool knows. Any other value is a usage error.
        /// </summary>
        public static readonly string[] KnownRules =
        {
            "AA0001",
            "AA0002",
            "AA0003",
            "AA0004",
            "AA0005",
            "AA0006",
            "AA0007"
        };

        /// <summary>
        /// The supported solution and project file names. A path with any other extension is a usage error.
        /// </summary>
        public static readonly string[] SupportedExtensions =
        {
            ".sln",
            ".slnx",
            ".csproj"
        };

        /// <summary>
        /// The baseline to gate on, or null.
        /// </summary>
        public string? BaselinePath { get; private set; }

        /// <summary>
        /// The exclude globs, in the order given.
        /// </summary>
        public List<string> ExcludePatterns { get; } = new List<string>();

        /// <summary>
        /// Whether the request was <c>--help</c>.
        /// </summary>
        public bool Help { get; private set; }

        /// <summary>
        /// The JSON report path, or null.
        /// </summary>
        public string? JsonPath { get; private set; }

        /// <summary>
        /// The solution or project to analyze.
        /// </summary>
        public string Path { get; private set; } = string.Empty;

        /// <summary>
        /// The rules to run, in the order given. Empty means all rules.
        /// </summary>
        public IReadOnlyList<string> Rules { get; private set; } = Array.Empty<string>();

        /// <summary>
        /// The SARIF report path, or null.
        /// </summary>
        public string? SarifPath { get; private set; }

        /// <summary>
        /// The lowest severity to report: warning or error.
        /// </summary>
        public string Severity { get; private set; } = "warning";

        /// <summary>
        /// The usage text printed by <c>--help</c> and after a usage error.
        /// </summary>
        public static string UsageText
        {
            get
            {
                return "usage: anointed-analyze <solution.sln|solution.slnx|project.csproj> [--rules AA0001,AA0007] "
                    + "[--severity warning|error] [--baseline <file>] [--write-baseline <file>] "
                    + "[--json <file>] [--sarif <file>] [--exclude <glob>]...\n"
                    + "\n"
                    + "Runs the AnointedAutomation.Analyzers rules over every C# project in the given solution or project.\n"
                    + "\n"
                    + "Options:\n"
                    + "  --rules <AA0001,AA0007>   The rules to run. Default: all of AA0001 to AA0007.\n"
                    + "  --severity <level>        Report findings at this severity or higher: warning or error. Default: warning.\n"
                    + "  --baseline <file>         Report and fail only on findings that are not in this baseline.\n"
                    + "  --write-baseline <file>   Write the current findings as a baseline and exit 0.\n"
                    + "  --json <file>             Write the findings as a JSON array.\n"
                    + "  --sarif <file>            Write the findings as a SARIF 2.1.0 log.\n"
                    + "  --exclude <glob>          Skip findings whose repo-relative path matches the glob. Repeatable.\n"
                    + "  --help, -h                Print this text and exit 0.\n"
                    + "\n"
                    + "Exit codes: 0 no findings (or no new findings with --baseline), 1 findings, 2 usage error, "
                    + "3 every project failed to load.\n"
                    + "\n"
                    + "A glob uses * for any characters within a path segment and ** for any characters across segments; "
                    + "a glob without a slash matches the file name.";
            }
        }

        /// <summary>
        /// The file to write the current findings to as a baseline, or null.
        /// </summary>
        public string? WriteBaselinePath { get; private set; }

        /// <summary>
        /// Parses the arguments.
        /// </summary>
        /// <param name="args">The arguments after the tool name.</param>
        /// <param name="command">The parsed command, or null on a usage error.</param>
        /// <param name="error">The usage error, or null on success.</param>
        /// <returns>True when the arguments are valid.</returns>
        public static bool TryParse(string[] args, out AnalyzeCommand? command, out string? error)
        {
            command = null;
            error = null;

            if (args == null || args.Length == 0)
            {
                error = "No path was given. " + UsageText;
                return false;
            }

            AnalyzeCommand parsed = new AnalyzeCommand();
            List<string> rules = new List<string>();
            string? path = null;
            int index = 0;
            while (index < args.Length)
            {
                string argument = args[index];
                if (IsHelpOption(argument))
                {
                    parsed.Help = true;
                    index++;
                    continue;
                }

                if (!argument.StartsWith("--", StringComparison.Ordinal))
                {
                    if (!TrySetPath(argument, ref path, out error))
                    {
                        return false;
                    }
                    index++;
                    continue;
                }

                if (!TryReadValue(args, ref index, out string value))
                {
                    error = "Option " + argument + " needs a value.";
                    return false;
                }

                if (!ApplyOption(argument, value, parsed, rules, out error))
                {
                    return false;
                }
                index++;
            }

            return Finish(parsed, path, rules, out command, out error);
        }

        private static bool ApplyOption(
            string argument,
            string value,
            AnalyzeCommand parsed,
            List<string> rules,
            out string? error)
        {
            error = null;
            switch (argument)
            {
                case "--rules":
                    return TryParseRules(value, rules, out error);
                case "--severity":
                    if (!TryParseSeverity(value, out error))
                    {
                        return false;
                    }
                    parsed.Severity = value.ToLowerInvariant();
                    return true;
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
                case "--exclude":
                    parsed.ExcludePatterns.Add(value);
                    return true;
                default:
                    error = "Unknown option '" + argument + "'. " + UsageText;
                    return false;
            }
        }

        private static bool Finish(
            AnalyzeCommand parsed,
            string? path,
            List<string> rules,
            out AnalyzeCommand? command,
            out string? error)
        {
            error = null;
            if (parsed.Help)
            {
                command = parsed;
                return true;
            }

            if (path == null)
            {
                command = null;
                error = "No path was given. " + UsageText;
                return false;
            }

            if (!IsSupportedPath(path, out error))
            {
                command = null;
                return false;
            }

            parsed.Path = path;
            parsed.Rules = rules;
            command = parsed;
            return true;
        }

        private static bool IsHelpOption(string argument)
        {
            return string.Equals(argument, "--help", StringComparison.Ordinal)
                || string.Equals(argument, "-h", StringComparison.Ordinal);
        }

        /// <summary>
        /// Checks that the path exists and has a supported solution or project extension.
        /// </summary>
        private static bool IsSupportedPath(string path, out string? error)
        {
            error = null;
            if (!File.Exists(path))
            {
                error = "The path does not exist: " + path;
                return false;
            }

            string extension = System.IO.Path.GetExtension(path);
            if (Array.IndexOf(SupportedExtensions, extension) < 0)
            {
                error = "Unsupported path '" + path + "'. Expected a .sln, .slnx or .csproj file.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Parses a comma-separated rule list and rejects unknown ids.
        /// </summary>
        private static bool TryParseRules(string value, List<string> rules, out string? error)
        {
            error = null;
            string[] parts = value.Split(',');
            foreach (string part in parts)
            {
                string rule = part.Trim();
                if (rule.Length == 0)
                {
                    error = "--rules contains an empty rule id.";
                    return false;
                }

                if (Array.IndexOf(KnownRules, rule) < 0)
                {
                    error = "Unknown rule '" + rule + "'. Known rules are AA0001 to AA0007.";
                    return false;
                }

                rules.Add(rule);
            }

            return true;
        }

        /// <summary>
        /// Accepts only warning or error for the report severity.
        /// </summary>
        private static bool TryParseSeverity(string value, out string? error)
        {
            error = null;
            if (string.Equals(value, "warning", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "error", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            error = "Unknown severity '" + value + "'. Use warning or error.";
            return false;
        }

        /// <summary>
        /// Reads the value of the option at <paramref name="index"/>, advancing the index past it.
        /// </summary>
        private static bool TryReadValue(string[] args, ref int index, out string value)
        {
            value = string.Empty;
            if (index + 1 >= args.Length)
            {
                return false;
            }

            value = args[index + 1];
            index++;
            return true;
        }

        private static bool TrySetPath(string argument, ref string? path, out string? error)
        {
            error = null;
            if (path != null)
            {
                error = "Only one path may be given; found '" + path + "' and '" + argument + "'.";
                return false;
            }

            path = argument;
            return true;
        }
    }
}
