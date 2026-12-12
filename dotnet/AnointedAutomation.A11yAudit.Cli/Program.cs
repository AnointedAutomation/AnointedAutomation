// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using AnointedAutomation.A11yAudit.Axe;
using AnointedAutomation.A11yAudit.Crawl;
using AnointedAutomation.A11yAudit.Report;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-a11y-audit</c> dotnet tool: it parses the arguments, crawls the site with the
    /// guarded fetcher, runs the native rules plus any axe-core JSON the caller gives it, writes the report and exits on
    /// the CI gate. Exit code 0 is a pass, 1 is a gate failure and 2 is a bad argument, so a pipeline can tell a real
    /// accessibility failure from a typo.
    /// </summary>
    internal static class Program
    {
        /// <summary>The exit code of a pass, and of help, version and the rule list.</summary>
        internal const int ExitPass = 0;

        /// <summary>The exit code of a run that fails the gate.</summary>
        internal const int ExitGateFailed = 1;

        /// <summary>The exit code for bad arguments or an unreadable input file.</summary>
        internal const int ExitInvalidArguments = 2;

        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>0 for a pass, 1 for a gate failure, 2 for bad arguments.</returns>
        internal static int Main(string[] args)
        {
            return Run(args, Console.Out, Console.Error);
        }

        /// <summary>Runs the tool with the writers the tests supply, so the console is never redirected.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the report and the help go.</param>
        /// <param name="error">Where the gate summary and the messages go.</param>
        /// <returns>0 for a pass, 1 for a gate failure, 2 for bad arguments.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            return Run(args, output, error, null);
        }

        /// <summary>Runs the tool over an injected transport, so a test audits without a network.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the report and the help go.</param>
        /// <param name="error">Where the gate summary and the messages go.</param>
        /// <param name="handler">The transport, or null for a real HTTP client.</param>
        /// <returns>0 for a pass, 1 for a gate failure, 2 for bad arguments.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static int Run(string[] args, TextWriter output, TextWriter error, CrawlHttpHandler? handler)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }
            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            CliOptions options;
            try
            {
                options = CliOptions.Parse(args);
            }
            catch (CliArgumentException exception)
            {
                LogMessage.Error("anointed-a11y-audit refused the arguments: " + exception.Message, exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                error.WriteLine("Run 'anointed-a11y-audit --help' for the options.");
                return ExitInvalidArguments;
            }

            if (options.help)
            {
                WriteUsage(output);
                return ExitPass;
            }
            if (options.version)
            {
                output.WriteLine(Version());
                return ExitPass;
            }
            if (options.listRules)
            {
                WriteRules(output);
                return ExitPass;
            }

            try
            {
                return Audit(options, output, error, handler);
            }
            catch (FileNotFoundException exception)
            {
                LogMessage.Error("anointed-a11y-audit could not read an input file.", exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                return ExitInvalidArguments;
            }
            catch (DirectoryNotFoundException exception)
            {
                LogMessage.Error("anointed-a11y-audit could not read an input file.", exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                return ExitInvalidArguments;
            }
            catch (ArgumentException exception)
            {
                LogMessage.Error("anointed-a11y-audit could not run the audit.", exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                return ExitInvalidArguments;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Error("anointed-a11y-audit could not write or read a file.", exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                return ExitInvalidArguments;
            }
            catch (IOException exception)
            {
                LogMessage.Error("anointed-a11y-audit could not write or read a file.", exception);
                error.WriteLine("anointed-a11y-audit: " + exception.Message);
                return ExitInvalidArguments;
            }
        }

        /// <summary>Audits the site, writes the report and judges the gate.</summary>
        /// <param name="options">The parsed arguments.</param>
        /// <param name="output">Where the report goes.</param>
        /// <param name="error">Where the gate summary goes.</param>
        /// <param name="handler">The transport, or null for a real HTTP client.</param>
        /// <returns>0 for a pass, 1 for a gate failure, 2 for an axe results file it cannot read.</returns>
        private static int Audit(CliOptions options, TextWriter output, TextWriter error, CrawlHttpHandler? handler)
        {
            // The count sits on the transport, so it sees every request the fetcher sends, redirect hops included.
            HostRequestLog requests = new HostRequestLog();
            CrawlHttpHandler transport = GuardedFetcher.DefaultHandler(options.userAgent);
            if (handler != null)
            {
                transport = handler;
            }

            GuardedFetcher fetcher = new GuardedFetcher(
                requests.Wrap(transport), GuardedFetcher.DefaultTimeout, GuardedFetcher.DefaultMaxBytes, options.userAgent);

            List<AxePageResults> imports = new List<AxePageResults>();
            for (int i = 0; i < options.AxePaths.Count; i++)
            {
                string path = options.AxePaths[i];
                try
                {
                    IReadOnlyList<AxePageResults> pages = AxeResultsImporter.Parse(File.ReadAllText(path), path);
                    imports.AddRange(pages);
                }
                catch (AxeImportException exception)
                {
                    LogMessage.Warning("A11yCli: axe results file " + path + " rejected", exception);
                    error.WriteLine("anointed-a11y-audit: " + exception.Message);
                    return ExitInvalidArguments;
                }
            }

            A11yBaseline? baseline = null;
            if (options.baselinePath != null)
            {
                baseline = A11yBaseline.Parse(File.ReadAllText(options.baselinePath));
            }

            List<string> pageUrls = new List<string>(options.PageUrls);
            if (options.urlFile != null)
            {
                pageUrls.AddRange(ReadUrlFile(options.urlFile));
            }

            string start;
            if (options.siteUrl != null)
            {
                start = options.siteUrl;
            }
            else if (pageUrls.Count > 0)
            {
                start = pageUrls[0];
            }
            else
            {
                throw new ArgumentException("The call names no page to audit.");
            }

            CrawlOptions crawl = new CrawlOptions(
                options.maxPages,
                options.respectRobots,
                options.useSitemap,
                pageUrls,
                options.delayMs,
                options.concurrency,
                options.followLinks);
            A11ySiteResult site = A11ySiteAuditor
                .RunAsync(start, crawl, fetcher, null, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            if (imports.Count > 0)
            {
                site = AxeResultsImporter.Merge(site, imports.AsReadOnly());
            }

            WriteReports(site, options, output);

            if (options.writeBaselinePath != null)
            {
                A11yBaseline written = A11yBaseline.FromResult(site);
                A11yBaseline.Write(options.writeBaselinePath, site);
                error.WriteLine(
                    "anointed-a11y-audit: wrote the baseline of " + written.Count.ToString(CultureInfo.InvariantCulture)
                    + " problem" + (written.Count == 1 ? string.Empty : "s") + " to "
                    + options.writeBaselinePath + ".");
            }

            requests.Write(error, site, options.delayMs);

            A11yGateResult gate = A11yGate.Evaluate(site, options.failOnImpact, options.failUnder, baseline);
            // An impact threshold judges its own count, so the summary still names the new problems it looked at.
            int counted = gate.newFailed;
            string countedLabel = "new problem";
            if (options.failOnImpact == null && options.failOn == FailOn.Any)
            {
                counted = gate.failed;
                countedLabel = "problem";
            }
            else if (options.failOnImpact == null && options.failOn == FailOn.Never)
            {
                counted = 0;
                countedLabel = "problem";
            }

            // An impact threshold fails on its own, so the count threshold only judges the modes that count.
            bool countPassed = options.failOnImpact != null || counted <= options.failUnder;

            // A site the audit could not reach is not a clean site, whatever --fail-on and --fail-under say.
            bool passed = countPassed && !gate.readNothing && !gate.failOnReached;
            string failOnName = options.failOnImpact == null
                ? FailOnName(options.failOn)
                : options.failOnImpact.Value.ToString().ToLowerInvariant();
            error.WriteLine(Summary(gate, site, failOnName, counted, countedLabel, passed));

            return passed ? ExitPass : ExitGateFailed;
        }

        /// <summary>Writes one report to the terminal or a file, or one file per format into the output directory.</summary>
        /// <param name="site">The run to write.</param>
        /// <param name="options">The parsed arguments.</param>
        /// <param name="output">Where a report without a file goes.</param>
        private static void WriteReports(A11ySiteResult site, CliOptions options, TextWriter output)
        {
            if (options.outDirPath != null)
            {
                Directory.CreateDirectory(options.outDirPath);
                IReadOnlyList<ReportFormat> formats = options.Formats;
                for (int i = 0; i < formats.Count; i++)
                {
                    string path = Path.Combine(options.outDirPath, ReportFileName(formats[i]));
                    File.WriteAllText(path, WriteReport(site, formats[i]));
                }

                return;
            }

            string report = WriteReport(site, options.Formats[0]);
            if (options.outputPath == null)
            {
                output.Write(report);
                if (!report.EndsWith("\n", StringComparison.Ordinal))
                {
                    output.WriteLine();
                }
            }
            else
            {
                File.WriteAllText(options.outputPath, report);
            }
        }

        /// <summary>Names the report file of one format, so an output directory holds one file per format.</summary>
        /// <param name="format">The format.</param>
        /// <returns>The file name, for example <c>a11y-report.json</c>.</returns>
        private static string ReportFileName(ReportFormat format)
        {
            switch (format)
            {
                case ReportFormat.Markdown:
                    return "a11y-report.md";
                case ReportFormat.Html:
                    return "a11y-report.html";
                case ReportFormat.Json:
                    return "a11y-report.json";
                case ReportFormat.Sarif:
                    return "a11y-report.sarif";
                default:
                    return "a11y-report.txt";
            }
        }

        /// <summary>Names the gate mode in the summary.</summary>
        /// <param name="failOn">The mode.</param>
        /// <returns>The name, for example <c>new</c>.</returns>
        private static string FailOnName(FailOn failOn)
        {
            switch (failOn)
            {
                case FailOn.Any:
                    return "any";
                case FailOn.Never:
                    return "none";
                default:
                    return "new";
            }
        }

        /// <summary>Writes the one line a pipeline reads: the pages read, the counts, the mode and the verdict.</summary>
        /// <param name="gate">The gate decision. Not null.</param>
        /// <param name="site">The run the gate judged. Not null.</param>
        /// <param name="failOnName">What the gate failed on, for example <c>new</c> or <c>serious</c>.</param>
        /// <param name="counted">How many problems the mode counted.</param>
        /// <param name="countedLabel">What one counted problem is called, for example <c>new problem</c>.</param>
        /// <param name="passed">True when the run passes the gate.</param>
        /// <returns>The summary line.</returns>
        private static string Summary(
            A11yGateResult gate,
            A11ySiteResult site,
            string failOnName,
            int counted,
            string countedLabel,
            bool passed)
        {
            string line = "anointed-a11y-audit: read " + gate.pagesRead.ToString(CultureInfo.InvariantCulture)
                + " of " + site.pagesAudited.ToString(CultureInfo.InvariantCulture)
                + (site.pagesAudited == 1 ? " page; " : " pages; ")
                + counted.ToString(CultureInfo.InvariantCulture) + " " + countedLabel
                + (counted == 1 ? string.Empty : "s") + " ("
                + gate.acceptedByBaseline.ToString(CultureInfo.InvariantCulture) + " accepted by the baseline, "
                + gate.needsReview.ToString(CultureInfo.InvariantCulture) + " to review), fail-under "
                + gate.failUnder.ToString(CultureInfo.InvariantCulture) + ": "
                + (passed ? "pass" : "fail") + " (fail-on " + failOnName + "), score "
                + gate.score.ToString(CultureInfo.InvariantCulture) + ".";
            if (gate.readNothing)
            {
                line += " No page could be read, so the gate fails.";
            }

            return line;
        }

        /// <summary>Reads the pages a URL file names, one per line, ignoring blank lines and comments.</summary>
        /// <param name="path">The file path.</param>
        /// <returns>The page URLs, in file order.</returns>
        private static IReadOnlyList<string> ReadUrlFile(string path)
        {
            List<string> pages = new List<string>();
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                pages.Add(line);
            }

            return pages.AsReadOnly();
        }

        /// <summary>Writes the report in the format the call asked for.</summary>
        /// <param name="site">The run to write.</param>
        /// <param name="format">The format.</param>
        /// <returns>The report text.</returns>
        private static string WriteReport(A11ySiteResult site, ReportFormat format)
        {
            switch (format)
            {
                case ReportFormat.Markdown:
                    return A11yReportWriter.ToMarkdown(site);
                case ReportFormat.Html:
                    return A11yReportWriter.ToHtml(site);
                case ReportFormat.Json:
                    return A11yJsonReport.Write(site);
                case ReportFormat.Sarif:
                    return A11ySarifExport.Write(site);
                default:
                    return A11yReportWriter.ToText(site);
            }
        }

        /// <summary>Writes every rule of the kit, so a user can see what is checked.</summary>
        /// <param name="writer">Where the list goes.</param>
        private static void WriteRules(TextWriter writer)
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                A11yRule rule = rules[i];
                writer.WriteLine(
                    rule.Id + "  WCAG " + string.Join(", ", rule.Criteria) + "  level " + rule.level
                    + "  " + rule.impact.ToString().ToLowerInvariant());
                writer.WriteLine("    " + rule.Help);
                writer.WriteLine("    " + rule.HelpUrl);
            }
        }

        /// <summary>Reads the tool's own version.</summary>
        /// <returns>The version as major.minor.build.</returns>
        /// <exception cref="InvalidOperationException">The assembly carries no version.</exception>
        private static string Version()
        {
            System.Version? version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version == null)
            {
                throw new InvalidOperationException("The tool assembly carries no version, so --version cannot answer.");
            }

            return version.Major + "." + version.Minor + "." + version.Build;
        }

        /// <summary>Writes the usage text.</summary>
        /// <param name="writer">Where the text goes.</param>
        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Usage: anointed-a11y-audit <url> [--options]");
            writer.WriteLine();
            writer.WriteLine("Audits a site against WCAG 2.2 AA, writes a plain-language report and fails the build on new problems.");
            writer.WriteLine();
            writer.WriteLine("Options:");
            writer.WriteLine("  --format <a,b,...>    Report format: text, markdown (md), html, json or sarif (default text).");
            writer.WriteLine("                        A comma list writes one report per format and needs --out-dir.");
            writer.WriteLine("  --output <path>       Write the report to a file instead of the terminal.");
            writer.WriteLine("  --out-dir <dir>       Write a11y-report.<ext> into the directory, one file per format.");
            writer.WriteLine("  --fail-on <what>      Count new problems (default), any problem or none, or name an impact");
            writer.WriteLine("                        (critical, serious, moderate, minor) that fails the gate on its own.");
            writer.WriteLine("  --fail-under <n>      How many counted problems still pass (default 0).");
            writer.WriteLine("  --max-pages <n>       How many pages to audit, 1 to 500 (default 50).");
            writer.WriteLine("  --pages               Crawl the whole site from <url> (default).");
            writer.WriteLine("  --no-pages            Keep the crawl to the start page and the pages the call names.");
            writer.WriteLine("  --respect-robots      Obey robots.txt (default).");
            writer.WriteLine("  --no-respect-robots   Read every page the crawl finds, even where robots.txt says no.");
            writer.WriteLine("  --concurrency <n>     How many page reads may run at once, 1 to 16 (default 1).");
            writer.WriteLine("  --delay-ms <n>        Milliseconds to wait before each read starts after the first, 0 to 600000 (default 0).");
            writer.WriteLine("  --user-agent <value>  Send this User-Agent with every read instead of the tool's own.");
            writer.WriteLine("  --url <page>          Audit one more page; repeat the option for more. --page-url is the same.");
            writer.WriteLine("  --url-file <path>     Read one page URL per line; blank lines and # comments are ignored.");
            writer.WriteLine("  --axe-results <path>  Merge an axe-core JSON result; repeat the option for more pages.");
            writer.WriteLine("  --baseline <path>     Do not count the problems this baseline accepts.");
            writer.WriteLine("  --write-baseline <path>  Write this run's problems as a baseline file.");
            writer.WriteLine("  --list-rules          List every rule, its WCAG criterion and its impact.");
            writer.WriteLine("  --help, -h            Show this help.");
            writer.WriteLine("  --version             Show the version.");
            writer.WriteLine();
            writer.WriteLine("Exit codes:");
            writer.WriteLine("  0  the run passes the gate, or the call asked for help, version or the rule list");
            writer.WriteLine("  1  the run has more counted problems than --fail-under allows, or it read no page");
            writer.WriteLine("  2  an argument or an input file was invalid");
            writer.WriteLine();
            writer.WriteLine("The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on");
            writer.WriteLine("hover need a browser and a person, and axe-core JSON covers them when you merge it with --axe-results.");
        }
    }
}
