// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Compliance;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// When the command exits non-zero.
    /// </summary>
    internal enum FailOn
    {
        /// <summary>
        /// Never fail; write the report only.
        /// </summary>
        None = 0,

        /// <summary>
        /// Fail when any control fails.
        /// </summary>
        Any = 1,

        /// <summary>
        /// Fail when a control fails that did not fail in the baseline.
        /// </summary>
        New = 2
    }

    /// <summary>
    /// One parsed <c>anointed-compliance run</c> invocation.
    /// </summary>
    internal sealed class ComplianceCommand
    {
        /// <summary>
        /// The baseline to compare against, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? BaselinePath { get; private set; }

        /// <summary>
        /// The globs given with <c>--exclude</c>, in order, applied on top of
        /// <see cref="ScanOptions.DefaultExcludePatterns"/>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public List<string> ExcludePatterns { get; } = new List<string>();

        /// <summary>
        /// When to exit non-zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public FailOn FailOn { get; private set; } = FailOn.New;

        /// <summary>
        /// The framework to audit.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ComplianceFramework Framework { get; private set; }

        /// <summary>
        /// Where to write the run JSON, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? JsonPath { get; private set; }

        /// <summary>
        /// The file limit given with <c>--max-files</c>, or <see cref="ScanOptions.DefaultMaxScannedFiles"/>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public int MaxFiles { get; private set; } = ScanOptions.DefaultMaxScannedFiles;

        /// <summary>
        /// The checkout to audit.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Path { get; private set; } = ".";

        /// <summary>
        /// Where to write the SARIF log, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? SarifPath { get; private set; }

        /// <summary>
        /// Where to write the Statement of Applicability draft, or null. Only an ISO/IEC 27001 run has one.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? SoaPath { get; private set; }

        /// <summary>
        /// Whether to rewrite the baseline with the current run.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool UpdateBaseline { get; private set; }

        /// <summary>
        /// Parses the arguments after the program name.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="command">The parsed command, or null on a usage error.</param>
        /// <param name="error">The usage error, or null on success.</param>
        /// <returns>True when the arguments are a valid run command.</returns>
        public static bool TryParse(string[] args, out ComplianceCommand? command, out string? error)
        {
            command = null;
            error = null;
            if (args == null || args.Length == 0)
            {
                error = "No command was given.";
                return false;
            }

            if (!string.Equals(args[0], "run", StringComparison.OrdinalIgnoreCase))
            {
                error = "Unknown command '" + args[0] + "'. The only command is 'run'.";
                return false;
            }

            ComplianceCommand parsed = new ComplianceCommand();
            if (!parsed.ParseOptions(args, out error) || !parsed.Validate(out error))
            {
                return false;
            }

            command = parsed;
            return true;
        }

        private bool ApplyOption(string argument, string value, out string? error)
        {
            error = null;
            switch (argument)
            {
                case "--framework":
                    if (!TryParseFramework(value, out ComplianceFramework framework))
                    {
                        error = "The framework '" + value + "' is not soc2, iso27001, hipaa or gdpr.";
                        return false;
                    }

                    Framework = framework;
                    break;
                case "--path":
                    Path = value;
                    break;
                case "--json":
                    JsonPath = value;
                    break;
                case "--sarif":
                    SarifPath = value;
                    break;
                case "--soa":
                    SoaPath = value;
                    break;
                case "--baseline":
                    BaselinePath = value;
                    break;
                default:
                    return ApplyPolicy(argument, value, out error);
            }
            return true;
        }

        private bool ApplyPolicy(string argument, string value, out string? error)
        {
            error = null;
            switch (argument)
            {
                case "--max-files":
                    if (!int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int maxFiles) || maxFiles < 1)
                    {
                        error = "The value '" + value + "' for --max-files is not a whole number of at least 1.";
                        return false;
                    }

                    MaxFiles = maxFiles;
                    break;
                case "--fail-on":
                    if (!TryParseFailOn(value, out FailOn failOn))
                    {
                        error = "The value '" + value + "' for --fail-on is not new, any or none.";
                        return false;
                    }

                    FailOn = failOn;
                    break;
                default:
                    error = "Unknown option '" + argument + "'.";
                    return false;
            }
            return true;
        }

        private bool ParseOptions(string[] args, out string? error)
        {
            error = null;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int i = 1;
            while (i < args.Length)
            {
                string argument = args[i++];
                if (string.Equals(argument, "--update-baseline", StringComparison.Ordinal))
                {
                    UpdateBaseline = true;
                    continue;
                }

                if (i >= args.Length)
                {
                    error = "The option '" + argument + "' needs a value.";
                    return false;
                }

                string value = args[i++];
                if (string.Equals(argument, "--exclude", StringComparison.Ordinal))
                {
                    if (!TryAddExclusion(value, out error))
                    {
                        return false;
                    }
                    continue;
                }
                if (!seen.Add(argument))
                {
                    error = "The option '" + argument + "' was given twice.";
                    return false;
                }
                if (!ApplyOption(argument, value, out error))
                {
                    return false;
                }
            }
            return true;
        }

        private bool TryAddExclusion(string value, out string? error)
        {
            error = null;
            try
            {
                // Compiled here only to reject a bad glob as a usage error before any file is read.
                _ = new ScanOptions(new[] { value }, ScanOptions.DefaultMaxScannedFiles, ScanOptions.DefaultTextCacheBytes);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("ComplianceCommand.TryParse: the --exclude glob '" + value + "' was rejected as a usage error.", ex);
                error = "The --exclude glob is not valid: " + ex.Message;
                return false;
            }

            ExcludePatterns.Add(value);
            return true;
        }

        /// <summary>
        /// Parses a fail-on value.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <param name="failOn">The mode.</param>
        /// <returns>True when the value is known.</returns>
        private static bool TryParseFailOn(string value, out FailOn failOn)
        {
            switch (value.ToLowerInvariant())
            {
                case "none":
                    failOn = FailOn.None;
                    return true;
                case "any":
                    failOn = FailOn.Any;
                    return true;
                case "new":
                    failOn = FailOn.New;
                    return true;
                default:
                    failOn = FailOn.New;
                    return false;
            }
        }

        /// <summary>
        /// Parses a framework name.
        /// </summary>
        /// <param name="value">The name.</param>
        /// <param name="framework">The framework.</param>
        /// <returns>True when the name is known.</returns>
        private static bool TryParseFramework(string value, out ComplianceFramework framework)
        {
            switch (value.ToLowerInvariant())
            {
                case "soc2":
                case "soc-2":
                    framework = ComplianceFramework.Soc2;
                    return true;
                case "iso27001":
                case "iso-27001":
                    framework = ComplianceFramework.Iso27001;
                    return true;
                case "hipaa":
                    framework = ComplianceFramework.Hipaa;
                    return true;
                case "gdpr":
                    framework = ComplianceFramework.Gdpr;
                    return true;
                default:
                    framework = ComplianceFramework.Unknown;
                    return false;
            }
        }

        private bool Validate(out string? error)
        {
            error = null;
            if (Framework == ComplianceFramework.Unknown)
            {
                error = "The --framework option is required (soc2, iso27001, hipaa or gdpr).";
                return false;
            }

            if (string.IsNullOrWhiteSpace(Path))
            {
                error = "The --path option needs a directory.";
                return false;
            }

            if (UpdateBaseline && BaselinePath == null)
            {
                error = "--update-baseline needs --baseline, so the file to write is known.";
                return false;
            }

            if (SoaPath != null && Framework != ComplianceFramework.Iso27001)
            {
                error = "--soa needs --framework iso27001, because a Statement of Applicability is an ISO/IEC 27001 document.";
                return false;
            }
            return true;
        }
    }
}
