// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>
    /// Launch options for the local MCP stdio adapter. Allowed roots are fixed at process start and never come from a tool call.
    /// </summary>
    internal sealed class McpServerOptions
    {
        /// <summary>The default maximum concurrent audits.</summary>
        public const int DefaultMaxConcurrentRuns = 1;

        /// <summary>The default maximum finding rows returned in one page.</summary>
        public const int DefaultMaxFindingsPage = 200;

        /// <summary>The default maximum run seconds.</summary>
        public const int DefaultMaxRunSeconds = 120;

        /// <summary>The default maximum stored runs.</summary>
        public const int DefaultMaxStoredRuns = 32;

        /// <summary>The default run retention in minutes.</summary>
        public const int DefaultRunTtlMinutes = 30;

        private const string UsageText = "anointed-compliance-mcp --root <directory> [--root <directory> ...] [--max-runs <n>] [--max-concurrent <n>] [--max-findings <n>] [--max-run-seconds <n>] [--ttl-minutes <n>]";

        /// <summary>Approved workspace roots; every audited or exported path must resolve under one of these.</summary>
        public IReadOnlyList<string> AllowedRoots { get; private set; } = Array.Empty<string>();

        /// <summary>Maximum concurrent audits.</summary>
        public int MaxConcurrentRuns { get; private set; } = DefaultMaxConcurrentRuns;

        /// <summary>Maximum findings returned per page.</summary>
        public int MaxFindingsPage { get; private set; } = DefaultMaxFindingsPage;

        /// <summary>Maximum audit duration.</summary>
        public TimeSpan MaxRunDuration { get; private set; } = TimeSpan.FromSeconds(DefaultMaxRunSeconds);

        /// <summary>Maximum stored runs before oldest expired/finished runs are removed.</summary>
        public int MaxStoredRuns { get; private set; } = DefaultMaxStoredRuns;

        /// <summary>How long a finished run is kept.</summary>
        public TimeSpan RunTtl { get; private set; } = TimeSpan.FromMinutes(DefaultRunTtlMinutes);

        /// <summary>
        /// Parses command-line arguments.
        /// </summary>
        /// <param name="args">Arguments after the program name.</param>
        /// <param name="options">The parsed options.</param>
        /// <param name="error">The usage error.</param>
        /// <returns>True on success.</returns>
        public static bool TryParse(string[] args, out McpServerOptions? options, out string? error)
        {
            options = null;
            error = null;
            if (args == null)
            {
                error = "No arguments were provided.";
                return false;
            }

            List<string> roots = new List<string>();
            McpServerOptions parsed = new McpServerOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--help", StringComparison.Ordinal) || string.Equals(arg, "-h", StringComparison.Ordinal))
                {
                    error = Usage();
                    return false;
                }

                if (!TryReadValue(args, ref i, out string value, out error))
                {
                    return false;
                }

                if (!TryApplyOption(parsed, roots, arg, value, out error))
                {
                    return false;
                }
            }

            if (roots.Count == 0)
            {
                error = "At least one --root is required.";
                return false;
            }

            List<string> normalized = new List<string>(roots.Count);
            foreach (string root in roots)
            {
                if (!TryNormalizeRoot(root, out string full, out error))
                {
                    return false;
                }
                normalized.Add(full);
            }

            parsed.AllowedRoots = normalized;
            options = parsed;
            return true;
        }


        /// <summary>Returns usage text.</summary>
        /// <returns>Usage.</returns>
        public static string Usage()
        {
            return UsageText;
        }
        private static bool SetInt(string value, string name, Action<int> set, out string? error)
        {
            error = null;
            if (!TryParsePositiveInt(value, out int parsedValue))
            {
                error = "The --" + name + " value is not a positive whole number.";
                return false;
            }
            set(parsedValue);
            return true;
        }

        private static bool TryApplyOption(McpServerOptions parsed, List<string> roots, string arg, string value, out string? error)
        {
            error = null;
            if (string.Equals(arg, "--root", StringComparison.Ordinal)) { roots.Add(value); return true; }
            if (string.Equals(arg, "--max-runs", StringComparison.Ordinal)) { return SetInt(value, "max-runs", n => parsed.MaxStoredRuns = n, out error); }
            if (string.Equals(arg, "--max-concurrent", StringComparison.Ordinal)) { return SetInt(value, "max-concurrent", n => parsed.MaxConcurrentRuns = n, out error); }
            if (string.Equals(arg, "--max-findings", StringComparison.Ordinal)) { return SetInt(value, "max-findings", n => parsed.MaxFindingsPage = n, out error); }
            if (string.Equals(arg, "--max-run-seconds", StringComparison.Ordinal)) { return SetInt(value, "max-run-seconds", n => parsed.MaxRunDuration = TimeSpan.FromSeconds(n), out error); }
            if (string.Equals(arg, "--ttl-minutes", StringComparison.Ordinal)) { return SetInt(value, "ttl-minutes", n => parsed.RunTtl = TimeSpan.FromMinutes(n), out error); }
            error = "Unknown option '" + arg + "'.";
            return false;
        }

        private static bool TryNormalizeRoot(string root, out string full, out string? error)
        {
            full = string.Empty;
            error = null;
            if (string.IsNullOrWhiteSpace(root))
            {
                error = "A --root value is empty.";
                return false;
            }

            string expanded;
            try
            {
                expanded = Path.GetFullPath(root);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                LogMessage.Warning("ComplianceMcp: invalid root path.", ex);
                error = "A --root value is not a valid path.";
                return false;
            }

            if (!Directory.Exists(expanded))
            {
                error = "The allowed root does not exist: " + expanded;
                return false;
            }

            if (PathSecurity.ContainsReparsePoint(expanded, expanded))
            {
                error = "The allowed root contains a reparse point: " + expanded;
                return false;
            }

            full = PathSecurity.NormalizeDirectory(expanded);
            return true;
        }

        private static bool TryParsePositiveInt(string value, out int parsed)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) && parsed > 0;
        }

        private static bool TryReadValue(string[] args, ref int index, out string value, out string? error)
        {
            value = string.Empty;
            error = null;
            string arg = args[index];
            if (string.Equals(arg, "--root", StringComparison.Ordinal) || string.Equals(arg, "--max-runs", StringComparison.Ordinal)
                || string.Equals(arg, "--max-concurrent", StringComparison.Ordinal) || string.Equals(arg, "--max-findings", StringComparison.Ordinal)
                || string.Equals(arg, "--max-run-seconds", StringComparison.Ordinal) || string.Equals(arg, "--ttl-minutes", StringComparison.Ordinal))
            {
                if (index + 1 >= args.Length)
                {
                    error = "The " + arg + " option needs a value.";
                    return false;
                }
                index++;
                value = args[index];
                return true;
            }

            error = "Unknown option '" + arg + "'.";
            return false;
        }
    }
}

