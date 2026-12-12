// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Cli;
using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    /// <summary>
    /// Covers #856: the CI gate command. Every audit test answers from a fake transport, so the tests run offline and
    /// prove the argument checking, the three exit codes, the report formats and the baseline.
    /// </summary>
    public class ProgramTests
    {
        /// <summary>A page that fails two rules: an image with no alt text and a form field with no label.</summary>
        private const string BrokenPage =
            "<html lang=\"en\"><head><title>Broken</title></head><body><main><img src=\"a.png\"><form><input type=\"text\" name=\"n\"></form></main></body></html>";

        /// <summary>A page that fails no rule.</summary>
        private const string GoodPage =
            "<html lang=\"en\"><head><title>Good</title></head><body><main><h1>Good</h1><img src=\"a.png\" alt=\"A\"></main></body></html>";

        /// <summary>Proves <c>--help</c> prints the usage and the exit codes, and returns 0.</summary>
        [Fact]
        public void Help_PrintsUsageAndReturnsZero()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "--help" }, output, error);

            Assert.Equal(0, exitCode);
            Assert.Contains("Usage: anointed-a11y", output.ToString());
            Assert.Contains("Exit codes:", output.ToString());
            Assert.Equal(string.Empty, error.ToString());
        }

        /// <summary>Proves <c>-h</c> is the same request as <c>--help</c>, so the short form is not an argument error.</summary>
        [Fact]
        public void ShortHelp_IsHelp()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "-h" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.Contains("Usage: anointed-a11y", output.ToString());
        }

        /// <summary>Proves <c>--version</c> prints a dotted version and returns 0, so a pipeline can record it.</summary>
        [Fact]
        public void Version_PrintsTheVersionAndReturnsZero()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "--version" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.Matches("^[0-9]+\\.[0-9]+\\.[0-9]+$", output.ToString().Trim());
        }

        /// <summary>Proves no argument is refused with code 2, so an empty pipeline call is not a pass.</summary>
        [Fact]
        public void NoArguments_ReturnTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(Array.Empty<string>(), new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("Name the site to audit", error.ToString());
        }

        /// <summary>Proves a null argument list is refused instead of read, so a caller error is not hidden.</summary>
        [Fact]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => Program.Run(null!, new StringWriter(), new StringWriter()));
        }

        /// <summary>Proves an unknown option is refused before any fetch, so a typo cannot run a different audit.</summary>
        [Fact]
        public void UnknownOption_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--colour" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("Unknown option '--colour'", error.ToString());
        }

        /// <summary>Proves a format the tool cannot write is refused with the list of formats it can.</summary>
        [Fact]
        public void UnknownFormat_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--format", "xml" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--format takes text, markdown, html, json or sarif", error.ToString());
        }

        /// <summary>Proves a page cap above the 500 ceiling is refused, so the ceiling cannot be raised by a typo.</summary>
        [Fact]
        public void PageCapAboveTheCeiling_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--max-pages", "501" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--max-pages", error.ToString());
        }

        /// <summary>Proves <c>--list-rules</c> names the rules with their WCAG criterion and returns 0.</summary>
        [Fact]
        public void ListRules_PrintsTheRules()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "--list-rules" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.Contains("img-alt  WCAG 1.1.1", output.ToString());
        }

        /// <summary>Proves a clean site passes the gate with exit code 0 and a plain-language report on the output.</summary>
        [Fact]
        public void CleanSite_PassesWithZero()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/" }, output, error, Handler(GoodPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("Accessibility report for https://example.com/", output.ToString());
            Assert.Contains("pass", error.ToString());
        }

        /// <summary>Proves a call with no gate flag fails on the new problems, so a broken site never passes by default.</summary>
        [Fact]
        public void BrokenSite_WithoutAGateFlag_CountsNewProblems()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/" }, new StringWriter(), error, Handler(BrokenPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("fail-on new", error.ToString());
        }

        /// <summary>Proves the gate fails the build on a new serious problem, so CI stops on a real accessibility failure.</summary>
        [Fact]
        public void BrokenSite_WithFailOnSerious_FailsWithOne()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "serious" },
                new StringWriter(),
                error,
                Handler(BrokenPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("fail-on serious", error.ToString());
        }

        /// <summary>Proves a count threshold above the run's problems lets the same run pass, so a team can start where it is.</summary>
        [Fact]
        public void BrokenSite_WithACountThreshold_Passes()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-under", "5" },
                new StringWriter(),
                error,
                Handler(BrokenPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("fail-under 5: pass", error.ToString());
        }

        /// <summary>Proves a written baseline makes the next run pass, which is how a team accepts today's problems.</summary>
        [Fact]
        public void WrittenBaseline_MakesTheNextRunPass()
        {
            string directory = NewDirectory();
            string baselinePath = Path.Combine(directory, "a11y-baseline.json");
            try
            {
                int first = Program.Run(
                    new[] { "https://example.com/", "--write-baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(BrokenPage));
                int second = Program.Run(
                    new[] { "https://example.com/", "--baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(BrokenPage));

                Assert.Equal(1, first);
                Assert.True(File.Exists(baselinePath));
                Assert.Equal(0, second);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves <c>--format json</c> writes the machine-readable run the npm kit also writes.</summary>
        [Fact]
        public void JsonFormat_WritesTheRun()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "10" },
                output,
                new StringWriter(),
                Handler(BrokenPage));

            Assert.Equal(0, exitCode);
            using (JsonDocument document = JsonDocument.Parse(output.ToString()))
            {
                Assert.Equal(1, document.RootElement.GetProperty("pagesAudited").GetInt32());
                Assert.True(document.RootElement.GetProperty("failedByImpact").GetProperty("critical").GetInt32() >= 1);
            }
        }

        /// <summary>Proves <c>--output</c> writes the report to a file and leaves the terminal for the gate summary.</summary>
        [Fact]
        public void OutputFile_ReceivesTheReport()
        {
            string directory = NewDirectory();
            string reportPath = Path.Combine(directory, "report.html");
            StringWriter output = new StringWriter();
            try
            {
                int exitCode = Program.Run(
                    new[] { "https://example.com/", "--format", "html", "--output", reportPath, "--fail-under", "10" },
                    output,
                    new StringWriter(),
                    Handler(BrokenPage));

                Assert.Equal(0, exitCode);
                Assert.Equal(string.Empty, output.ToString());
                Assert.StartsWith("<!DOCTYPE html>", File.ReadAllText(reportPath));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves the run log counts the requests of one host, so #860 can show what the run asked for.</summary>
        [Fact]
        public void RunLog_CountsTheRequestsOfOneHost()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-under", "100" },
                new StringWriter(),
                error,
                RunLogHandler());

            Assert.Equal(0, exitCode);
            Assert.Contains(
                "anointed-a11y-audit: example.com: 4 requests, 2 pages read, 1 path kept out by robots.txt, no delay between requests.",
                error.ToString());
        }

        /// <summary>
        /// Proves each host line states the pacing, so a saved run log shows that the crawl did not pause between requests
        /// when no delay is set (issue #998 asks for the delay used).
        /// </summary>
        [Fact]
        public void RunLog_StatesThatNoDelayWasUsed()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--url", "https://other.example/x", "--fail-under", "100" },
                new StringWriter(),
                error,
                RunLogHandler());

            Assert.Equal(0, exitCode);
            Assert.Equal(
                new[]
                {
                    "anointed-a11y-audit: example.com: 4 requests, 2 pages read, 1 path kept out by robots.txt, no delay between requests.",
                    "anointed-a11y-audit: other.example: 1 request, 1 page read, no delay between requests.",
                },
                RunLogLines(error.ToString()));
        }

        /// <summary>
        /// Proves each host line states the configured delay, so a saved run log shows the pacing a delayed crawl used
        /// (issue #998 asks for the delay used).
        /// </summary>
        [Fact]
        public void RunLog_StatesTheDelayUsed()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--delay-ms", "250", "--fail-under", "100" },
                new StringWriter(),
                error,
                RunLogHandler());

            Assert.Equal(0, exitCode);
            Assert.Contains(
                "anointed-a11y-audit: example.com: 4 requests, 2 pages read, 1 path kept out by robots.txt, 250 ms delay between pages.",
                error.ToString());
        }

        /// <summary>Proves the run log writes one line per host, so a run that names another host shows it.</summary>
        [Fact]
        public void RunLog_ListsEachHostWithItsOwnCount()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--url", "https://other.example/x", "--fail-under", "100" },
                new StringWriter(),
                error,
                RunLogHandler());

            Assert.Equal(0, exitCode);
            Assert.Contains("anointed-a11y-audit: example.com: 4 requests, 2 pages read, 1 path kept out by robots.txt, no delay between requests.", error.ToString());
            Assert.Contains("anointed-a11y-audit: other.example: 1 request, 1 page read, no delay between requests.", error.ToString());
        }

        /// <summary>Proves a run that sent no request says so, so an empty run log is not read as a clean crawl.</summary>
        [Fact]
        public void RunLog_SaysWhenNoRequestWasSent()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "http://127.0.0.1/", "--fail-under", "100" },
                new StringWriter(),
                error,
                RunLogHandler());

            Assert.Equal(1, exitCode);
            Assert.Contains("anointed-a11y-audit: 0 requests sent", error.ToString());
        }

        /// <summary>Proves the JSON report carries the two skip counts, so a stored run says what the crawl left out.</summary>
        [Fact]
        public void JsonFormat_CarriesTheSkipCounts()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "100" },
                output,
                new StringWriter(),
                RunLogHandler());

            Assert.Equal(0, exitCode);
            using (JsonDocument document = JsonDocument.Parse(output.ToString()))
            {
                Assert.Equal(1, document.RootElement.GetProperty("pagesSkippedByRobots").GetInt32());
                Assert.Equal(0, document.RootElement.GetProperty("pagesSkippedByCap").GetInt32());
            }
        }

        /// <summary>Proves a missing input file is a bad argument (exit 2), not a passing audit.</summary>
        [Fact]
        public void MissingAxeFile_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--axe-results", Path.Combine(Path.GetTempPath(), "no-such-axe-report.json") },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("anointed-a11y-audit:", error.ToString());
        }

        /// <summary>
        /// Proves a site that answered no page does not pass: the run exits 1 and the summary says how many pages it read,
        /// so a network problem cannot read as a clean site.
        /// </summary>
        [Fact]
        public void UnreadableSite_FailsWithOneAndSaysItReadNoPage()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-under", "10" },
                new StringWriter(),
                error,
                FailingHandler());

            Assert.Equal(1, exitCode);
            Assert.Contains("read 0 of 1 page", error.ToString());
            Assert.Contains("fail-under 10: fail", error.ToString());
            Assert.Contains("No page could be read", error.ToString());
        }

        /// <summary>Proves a run that read a page names the pages read in its summary, so a pass shows what was checked.</summary>
        [Fact]
        public void ReadableSite_SaysHowManyPagesItRead()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/" }, new StringWriter(), error, Handler(GoodPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("read 1 of 1 page; 0 new problems", error.ToString());
            Assert.DoesNotContain("No page could be read", error.ToString());
        }

        /// <summary>Answers every page with HTTP 503, so a CLI test can see a run that read no page.</summary>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler FailingHandler()
        {
            return (Uri uri, CancellationToken cancellationToken) =>
                Task.FromResult(new CrawlHttpResponse(503, "text/plain", Array.Empty<byte>(), null));
        }

        /// <summary>Answers every path with one page, so a CLI test never touches the network.</summary>
        /// <param name="html">The page body of the site.</param>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler Handler(string html)
        {
            return (Uri uri, CancellationToken cancellationToken) =>
            {
                if (string.Equals(uri.AbsolutePath, "/robots.txt", StringComparison.Ordinal)
                    || string.Equals(uri.AbsolutePath, "/sitemap.xml", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
                }

                return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), null));
            };
        }

        /// <summary>Filters the run log lines out of stderr, so a test can pin the lines in order.</summary>
        /// <param name="error">The stderr text.</param>
        /// <returns>The run log lines, with their line breaks removed.</returns>
        private static string[] RunLogLines(string error)
        {
            List<string> lines = new List<string>();
            string[] parts = error.Split('\n');
            for (int i = 0; i < parts.Length; i++)
            {
                string line = parts[i].Trim();
                if (line.StartsWith("anointed-a11y-audit: ", StringComparison.Ordinal) && line.Contains(" read, "))
                {
                    lines.Add(line);
                }
            }

            return lines.ToArray();
        }

        /// <summary>
        /// Answers a site whose home page links one page robots.txt allows and one it disallows, so a run log test
        /// counts four requests and two pages and reads a real robots.txt.
        /// </summary>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler RunLogHandler()
        {
            const string home = "<html lang=\"en\"><head><title>Home</title></head><body><main><h1>Home</h1>"
                + "<a href=\"/private\">Private</a><a href=\"/b\">B</a></main></body></html>";
            const string robots = "User-agent: *\nDisallow: /private\n";
            return (Uri uri, CancellationToken cancellationToken) =>
            {
                if (string.Equals(uri.AbsolutePath, "/robots.txt", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(200, "text/plain", Encoding.UTF8.GetBytes(robots), null));
                }
                if (string.Equals(uri.AbsolutePath, "/sitemap.xml", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
                }
                if (string.Equals(uri.AbsolutePath, "/", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(home), null));
                }

                return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(GoodPage), null));
            };
        }

        /// <summary>Creates an empty temporary directory for a test's files.</summary>
        /// <returns>The directory path.</returns>
        private static string NewDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "a11y-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
