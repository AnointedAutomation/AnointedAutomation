// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Crawl;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>The report format a call asks for.</summary>
    internal enum ReportFormat
    {
        /// <summary>Plain text for a terminal or a plain file.</summary>
        Text = 1,

        /// <summary>Markdown for a pull request or a wiki page.</summary>
        Markdown = 2,

        /// <summary>One HTML page for a person who does not read a terminal.</summary>
        Html = 3,

        /// <summary>The run as JSON, in the shape the npm kit writes.</summary>
        Json = 4,

        /// <summary>SARIF 2.1.0 for code scanning.</summary>
        Sarif = 5
    }

    /// <summary>What the gate counts: the failures a run adds, every failure, or nothing.</summary>
    internal enum FailOn
    {
        /// <summary>Not determined; the enum convention for value 0. A call never runs the gate in this mode.</summary>
        Unknown = 0,

        /// <summary>Count the failed findings the baseline does not accept. The default.</summary>
        New = 1,

        /// <summary>Count every failed finding, accepted by the baseline or not.</summary>
        Any = 2,

        /// <summary>Count nothing, so the gate always passes; the report still lists every problem.</summary>
        Never = 3
    }

    /// <summary>
    /// The arguments of one call, parsed once and checked before anything is fetched, so a bad argument fails with a
    /// clear message and exit code 2 instead of a partial audit.
    /// </summary>
    internal sealed class CliOptions
    {
        /// <summary>The largest fail-under value a call may pass.</summary>
        internal const int MaxFailUnder = 100000;

        /// <summary>The prefix of every option error message.</summary>
        private const string OptionLabel = "The option ";

        private readonly List<string> _axePaths = new List<string>();

        private readonly List<ReportFormat> _formats = new List<ReportFormat> { ReportFormat.Text };

        private readonly List<string> _pageUrls = new List<string>();

        /// <summary>The axe-core results files to import, in the order given.</summary>
        internal IReadOnlyList<string> AxePaths { get { return _axePaths.AsReadOnly(); } }

        /// <summary>The baseline file to read, or null.</summary>
        internal string? baselinePath { get; private set; }

        /// <summary>How long to wait between two page reads, in milliseconds. 250 by default.</summary>
        internal int delayMs { get; private set; } = CrawlOptions.DefaultDelayMs;

        /// <summary>What the gate counts.</summary>
        internal FailOn failOn { get; private set; } = FailOn.New;

        /// <summary>How many counted findings still pass.</summary>
        internal int failUnder { get; private set; }

        /// <summary>The report formats, in the order given. Text unless the call asked for another.</summary>
        internal IReadOnlyList<ReportFormat> Formats { get { return _formats.AsReadOnly(); } }

        /// <summary>True when the call asks for help.</summary>
        internal bool help { get; private set; }

        /// <summary>True when the call asks for the rule list.</summary>
        internal bool listRules { get; private set; }

        /// <summary>How many pages to audit at most.</summary>
        internal int maxPages { get; private set; } = CrawlOptions.DefaultMaxPages;

        /// <summary>The directory that receives one report per format, or null.</summary>
        internal string? outDirPath { get; private set; }

        /// <summary>Where the one report goes, or null for the output writer.</summary>
        internal string? outputPath { get; private set; }

        /// <summary>The extra pages to audit, in the order given.</summary>
        internal IReadOnlyList<string> PageUrls { get { return _pageUrls.AsReadOnly(); } }

        /// <summary>True to keep out the paths robots.txt disallows. The default.</summary>
        internal bool respectRobots { get; private set; } = true;

        /// <summary>The site URL to audit, or null when the call does not audit.</summary>
        internal string? siteUrl { get; private set; }

        /// <summary>The agent every read names itself with. The tool's own unless the call asked for another.</summary>
        internal string userAgent { get; private set; } = GuardedFetcher.DefaultUserAgent;

        /// <summary>True to add the pages of the sitemap to the crawl. The default.</summary>
        internal bool useSitemap { get; private set; } = true;

        /// <summary>True when the call asks for the version.</summary>
        internal bool version { get; private set; }

        /// <summary>Where to write a baseline of this run, or null.</summary>
        internal string? writeBaselinePath { get; private set; }

        /// <summary>Reads the arguments of one call.</summary>
        /// <param name="args">The command-line arguments. Not null.</param>
        /// <returns>The parsed options.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> is null.</exception>
        /// <exception cref="CliArgumentException">An argument is missing, unknown or out of range.</exception>
        internal static CliOptions Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            CliOptions options = new CliOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (ApplyOption(options, args, ref i, argument))
                {
                    continue;
                }
                if (argument.StartsWith("-", StringComparison.Ordinal))
                {
                    throw new CliArgumentException("Unknown option '" + argument + "'.");
                }
                if (options.siteUrl != null)
                {
                    throw new CliArgumentException(
                        "The call names two sites ('" + options.siteUrl + "' and '" + argument + "'). Name one, and put extra pages after --url.");
                }
                options.siteUrl = argument;
            }

            ValidateOptions(options);
            return options;
        }

        /// <summary>Applies a flag option, or returns false when the argument is not one.</summary>
        /// <param name="options">The options to update.</param>
        /// <param name="argument">The argument to read.</param>
        /// <returns>True when the argument was a flag option.</returns>
        private static bool ApplyFlagOption(CliOptions options, string argument)
        {
            switch (argument)
            {
                case "--help":
                case "-h":
                    options.help = true;
                    return true;
                case "--version":
                    options.version = true;
                    return true;
                case "--list-rules":
                    options.listRules = true;
                    return true;
                case "--pages":
                    options.useSitemap = true;
                    return true;
                case "--no-pages":
                    options.useSitemap = false;
                    return true;
                case "--respect-robots":
                    options.respectRobots = true;
                    return true;
                case "--no-respect-robots":
                    options.respectRobots = false;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Applies any option, or returns false when the argument is positional.</summary>
        /// <param name="options">The options to update.</param>
        /// <param name="args">The arguments.</param>
        /// <param name="index">The index of the option; it moves to the value.</param>
        /// <param name="argument">The argument to read.</param>
        /// <returns>True when the argument was an option.</returns>
        private static bool ApplyOption(CliOptions options, string[] args, ref int index, string argument)
        {
            if (ApplyFlagOption(options, argument))
            {
                return true;
            }
            if (ApplyPathOption(options, args, ref index, argument))
            {
                return true;
            }

            return ApplyValueOption(options, args, ref index, argument);
        }

        /// <summary>Applies a path option, or returns false when the argument is not one.</summary>
        /// <param name="options">The options to update.</param>
        /// <param name="args">The arguments.</param>
        /// <param name="index">The index of the option; it moves to the value.</param>
        /// <param name="argument">The argument to read.</param>
        /// <returns>True when the argument was a path option.</returns>
        private static bool ApplyPathOption(CliOptions options, string[] args, ref int index, string argument)
        {
            switch (argument)
            {
                case "--output":
                    options.outputPath = Next(args, ref index, argument);
                    return true;
                case "--out-dir":
                    options.outDirPath = Next(args, ref index, argument);
                    return true;
                case "--axe-results":
                    options._axePaths.Add(Next(args, ref index, argument));
                    return true;
                case "--baseline":
                    options.baselinePath = Next(args, ref index, argument);
                    return true;
                case "--write-baseline":
                    options.writeBaselinePath = Next(args, ref index, argument);
                    return true;
                case "--url":
                    options._pageUrls.Add(Next(args, ref index, argument));
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Applies a value option, or returns false when the argument is not one.</summary>
        /// <param name="options">The options to update.</param>
        /// <param name="args">The arguments.</param>
        /// <param name="index">The index of the option; it moves to the value.</param>
        /// <param name="argument">The argument to read.</param>
        /// <returns>True when the argument was a value option.</returns>
        private static bool ApplyValueOption(CliOptions options, string[] args, ref int index, string argument)
        {
            switch (argument)
            {
                case "--format":
                    options.SetFormats(Next(args, ref index, argument));
                    return true;
                case "--fail-on":
                    options.failOn = ParseFailOn(Next(args, ref index, argument));
                    return true;
                case "--fail-under":
                    options.failUnder = ParseNumber(Next(args, ref index, argument), argument, 0, MaxFailUnder);
                    return true;
                case "--max-pages":
                    options.maxPages = ParseNumber(Next(args, ref index, argument), argument, 1, CrawlOptions.MaxPageCeiling);
                    return true;
                case "--delay-ms":
                    options.delayMs = ParseNumber(Next(args, ref index, argument), argument, 0, CrawlOptions.MaxDelayMs);
                    return true;
                case "--user-agent":
                    options.userAgent = ParseUserAgent(Next(args, ref index, argument));
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Reads the value of an option that needs one.</summary>
        /// <param name="args">The arguments.</param>
        /// <param name="index">The index of the option; it moves to the value.</param>
        /// <param name="option">The option name, for the message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="CliArgumentException">The option has no value.</exception>
        private static string Next(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
            {
                throw new CliArgumentException(OptionLabel + option + " needs a value.");
            }

            index++;
            string value = args[index];
            if (value.Length == 0)
            {
                throw new CliArgumentException(OptionLabel + option + " needs a value that is not empty.");
            }

            return value;
        }

        /// <summary>Reads what the gate counts.</summary>
        /// <param name="value">The name.</param>
        /// <returns>The mode.</returns>
        /// <exception cref="CliArgumentException">The name is not a mode.</exception>
        private static FailOn ParseFailOn(string value)
        {
            switch (value.ToLowerInvariant())
            {
                case "new":
                    return FailOn.New;
                case "any":
                    return FailOn.Any;
                case "none":
                    return FailOn.Never;
                default:
                    throw new CliArgumentException(
                        "The option --fail-on takes new, any or none, not '" + value + "'.");
            }
        }

        /// <summary>Reads a report format name.</summary>
        /// <param name="value">The name.</param>
        /// <returns>The format.</returns>
        /// <exception cref="CliArgumentException">The name is not a format.</exception>
        private static ReportFormat ParseFormat(string value)
        {
            switch (value.ToLowerInvariant())
            {
                case "text":
                    return ReportFormat.Text;
                case "markdown":
                case "md":
                    return ReportFormat.Markdown;
                case "html":
                    return ReportFormat.Html;
                case "json":
                    return ReportFormat.Json;
                case "sarif":
                    return ReportFormat.Sarif;
                default:
                    throw new CliArgumentException(
                        "The option --format takes text, markdown, html, json or sarif, not '" + value + "'.");
            }
        }

        /// <summary>Reads a whole number inside a range.</summary>
        /// <param name="value">The text to read.</param>
        /// <param name="option">The option name, for the message.</param>
        /// <param name="min">The smallest accepted value.</param>
        /// <param name="max">The largest accepted value.</param>
        /// <returns>The number.</returns>
        /// <exception cref="CliArgumentException">The value is not a whole number in the range.</exception>
        private static int ParseNumber(string value, string option, int min, int max)
        {
            int number;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number))
            {
                throw new CliArgumentException(OptionLabel + option + " needs a whole number, not '" + value + "'.");
            }
            if (number < min || number > max)
            {
                throw new CliArgumentException(
                    OptionLabel + option + " takes " + min.ToString(CultureInfo.InvariantCulture) + " to "
                    + max.ToString(CultureInfo.InvariantCulture) + ", not " + value + ".");
            }

            return number;
        }

        /// <summary>Reads the agent every read names itself with.</summary>
        /// <param name="value">The agent string.</param>
        /// <returns>The agent.</returns>
        /// <exception cref="CliArgumentException">The value is blank.</exception>
        private static string ParseUserAgent(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new CliArgumentException("The option --user-agent needs a value that is not blank.");
            }

            return value;
        }

        /// <summary>Reads the report formats of one comma list, in the order given.</summary>
        /// <param name="value">The list, for example <c>json,md,html</c>.</param>
        /// <exception cref="CliArgumentException">A name is not a format, or a format is named twice.</exception>
        private void SetFormats(string value)
        {
            string[] names = value.Split(',');
            List<ReportFormat> parsed = new List<ReportFormat>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                ReportFormat format = ParseFormat(names[i].Trim());
                for (int p = 0; p < parsed.Count; p++)
                {
                    if (parsed[p] == format)
                    {
                        throw new CliArgumentException("The option --format names one format twice.");
                    }
                }

                parsed.Add(format);
            }

            _formats.Clear();
            _formats.AddRange(parsed);
        }

        /// <summary>Checks the option combinations that need more than one argument.</summary>
        /// <param name="options">The parsed options.</param>
        private static void ValidateOptions(CliOptions options)
        {
            if (options.outputPath != null && options.outDirPath != null)
            {
                throw new CliArgumentException("The call names two places for the report; give --output or --out-dir, not both.");
            }
            if (options._formats.Count > 1 && options.outDirPath == null)
            {
                throw new CliArgumentException(
                    "The option --format with a comma list needs --out-dir, so each report has its own file.");
            }
            if (!options.help && !options.version && !options.listRules && options.siteUrl == null)
            {
                throw new CliArgumentException("Name the site to audit, or ask for --help.");
            }
        }
    }

    /// <summary>A bad argument: the call cannot run, and the tool answers with exit code 2.</summary>
    public sealed class CliArgumentException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">The message for the user.</param>
        public CliArgumentException(string message)
            : base(message)
        {
        }
    }
}
