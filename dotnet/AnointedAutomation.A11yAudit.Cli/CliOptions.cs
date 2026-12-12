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

    /// <summary>
    /// The arguments of one call, parsed once and checked before anything is fetched, so a bad argument fails with a
    /// clear message and exit code 2 instead of a partial audit.
    /// </summary>
    internal sealed class CliOptions
    {
        /// <summary>The largest fail-under value a call may pass.</summary>
        internal const int MaxFailUnder = 100000;

        private readonly List<string> _pageUrls = new List<string>();
        private readonly List<string> _axePaths = new List<string>();

        /// <summary>True when the call asks for help.</summary>
        internal bool help { get; private set; }

        /// <summary>True when the call asks for the version.</summary>
        internal bool version { get; private set; }

        /// <summary>True when the call asks for the rule list.</summary>
        internal bool listRules { get; private set; }

        /// <summary>The site URL to audit, or null when the call does not audit.</summary>
        internal string? siteUrl { get; private set; }

        /// <summary>The extra pages to audit, in the order given.</summary>
        internal IReadOnlyList<string> PageUrls { get { return _pageUrls.AsReadOnly(); } }

        /// <summary>The report format. Text unless the call asked for another.</summary>
        internal ReportFormat Format { get; private set; } = ReportFormat.Text;

        /// <summary>Where the report goes, or null for the output writer.</summary>
        internal string? outputPath { get; private set; }

        /// <summary>How many new failures still pass.</summary>
        internal int failUnder { get; private set; }

        /// <summary>How many pages to audit at most.</summary>
        internal int maxPages { get; private set; } = CrawlOptions.DefaultMaxPages;

        /// <summary>The axe-core results files to import, in the order given.</summary>
        internal IReadOnlyList<string> AxePaths { get { return _axePaths.AsReadOnly(); } }

        /// <summary>The baseline file to read, or null.</summary>
        internal string? baselinePath { get; private set; }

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
                switch (argument)
                {
                    case "--help":
                    case "-h":
                        options.help = true;
                        break;
                    case "--version":
                        options.version = true;
                        break;
                    case "--list-rules":
                        options.listRules = true;
                        break;
                    case "--format":
                        options.Format = ParseFormat(Next(args, ref i, argument));
                        break;
                    case "--output":
                        options.outputPath = Next(args, ref i, argument);
                        break;
                    case "--fail-under":
                        options.failUnder = ParseNumber(Next(args, ref i, argument), argument, 0, MaxFailUnder);
                        break;
                    case "--max-pages":
                        options.maxPages = ParseNumber(Next(args, ref i, argument), argument, 1, CrawlOptions.MaxPageCeiling);
                        break;
                    case "--axe-results":
                        options._axePaths.Add(Next(args, ref i, argument));
                        break;
                    case "--baseline":
                        options.baselinePath = Next(args, ref i, argument);
                        break;
                    case "--write-baseline":
                        options.writeBaselinePath = Next(args, ref i, argument);
                        break;
                    case "--url":
                        options._pageUrls.Add(Next(args, ref i, argument));
                        break;
                    default:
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
                        break;
                }
            }

            if (!options.help && !options.version && !options.listRules && options.siteUrl == null)
            {
                throw new CliArgumentException("Name the site to audit, or ask for --help.");
            }

            return options;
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
                throw new CliArgumentException("The option " + option + " needs a value.");
            }

            index++;
            string value = args[index];
            if (value.Length == 0)
            {
                throw new CliArgumentException("The option " + option + " needs a value that is not empty.");
            }

            return value;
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
                throw new CliArgumentException("The option " + option + " needs a whole number, not '" + value + "'.");
            }
            if (number < min || number > max)
            {
                throw new CliArgumentException(
                    "The option " + option + " takes " + min.ToString(CultureInfo.InvariantCulture) + " to "
                    + max.ToString(CultureInfo.InvariantCulture) + ", not " + value + ".");
            }

            return number;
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
    }

    /// <summary>A bad argument: the call cannot run, and the tool answers with exit code 2.</summary>
    internal sealed class CliArgumentException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">The message for the user.</param>
        internal CliArgumentException(string message)
            : base(message)
        {
        }
    }
}
