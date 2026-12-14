// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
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
    /// Covers #996: the trial command the #856 and #860 documents use runs, so <c>--pages</c>, <c>--respect-robots</c>,
    /// <c>--delay-ms</c>, <c>--user-agent</c>, <c>--out-dir</c>, <c>--fail-on</c> and a comma list for <c>--format</c>
    /// are all real flags. Every audit test answers from a fake transport, so the tests run offline.
    /// </summary>
    public class TrialFlagTests
    {
        /// <summary>A page that fails two rules, so the gate has something to count.</summary>
        private const string BrokenPage =
            "<html lang=\"en\"><head><title>Broken</title></head><body><main><img src=\"a.png\"><form><input type=\"text\" name=\"n\"></form></main></body></html>";

        /// <summary>A page that passes every native rule.</summary>
        private const string GoodPage =
            "<html lang=\"en\"><head><title>Good</title></head><body><main><h1>Good</h1><img src=\"a.png\" alt=\"A\"></main></body></html>";

        /// <summary>Proves the whole documented trial command is accepted and writes one file per format.</summary>
        [Fact]
        public void TrialCommand_WritesOneFilePerFormat()
        {
            string directory = NewDirectory();
            StringWriter error = new StringWriter();
            try
            {
                int exitCode = Program.Run(
                    new[]
                    {
                        "https://example.com/",
                        "--pages",
                        "--max-pages", "50",
                        "--format", "json,md,html",
                        "--respect-robots",
                        "--delay-ms", "250",
                        "--user-agent", "anointed-a11y-trial/1.0",
                        "--out-dir", directory,
                        "--fail-under", "10"
                    },
                    new StringWriter(),
                    error,
                    Handler(BrokenPage));

                Assert.Equal(0, exitCode);
                Assert.DoesNotContain("Unknown option", error.ToString());
                Assert.StartsWith("{", File.ReadAllText(Path.Combine(directory, "a11y-report.json")));
                Assert.Contains("# Accessibility report", File.ReadAllText(Path.Combine(directory, "a11y-report.md")));
                Assert.StartsWith("<!DOCTYPE html>", File.ReadAllText(Path.Combine(directory, "a11y-report.html")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves a comma list for <c>--format</c> is refused without <c>--out-dir</c>, so two reports never share one stream.</summary>
        [Fact]
        public void FormatCommaList_WithoutOutDir_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--format", "json,md" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--out-dir", error.ToString());
        }

        /// <summary>Proves naming both a file and a directory for the report is refused, so the tool never guesses.</summary>
        [Fact]
        public void OutputAndOutDir_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--output", "r.html", "--out-dir", "." },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--output or --out-dir, not both", error.ToString());
        }

        /// <summary>Proves one format named twice in the list is refused, so a run cannot write one file twice.</summary>
        [Fact]
        public void FormatListWithADuplicate_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--format", "json,json", "--out-dir", "." },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("names one format twice", error.ToString());
        }

        /// <summary>Proves <c>--fail-on any</c> counts a problem the baseline accepts, so a team can fail on every problem.</summary>
        [Fact]
        public void FailOnAny_CountsAProblemTheBaselineAccepts()
        {
            string directory = NewDirectory();
            string baselinePath = Path.Combine(directory, "a11y-baseline.json");
            try
            {
                int written = Program.Run(
                    new[] { "https://example.com/", "--write-baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(BrokenPage));
                StringWriter error = new StringWriter();
                int exitCode = Program.Run(
                    new[] { "https://example.com/", "--baseline", baselinePath, "--fail-on", "any" },
                    new StringWriter(),
                    error,
                    Handler(BrokenPage));

                Assert.Equal(1, written);
                Assert.Equal(1, exitCode);
                Assert.Contains("fail-on any", error.ToString());
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves <c>--fail-on none</c> passes a site with problems, so a trial run can collect a report first.</summary>
        [Fact]
        public void FailOnNone_PassesASiteWithProblems()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "none" },
                new StringWriter(),
                error,
                Handler(BrokenPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("fail-on none", error.ToString());
        }

        /// <summary>Proves a run that read no page fails even with <c>--fail-on none</c>, so an unreachable site never passes.</summary>
        [Fact]
        public void FailOnNone_RunThatReadNoPage_Fails()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "none" },
                new StringWriter(),
                error,
                (Uri uri, CancellationToken cancellationToken) => Task.FromResult(
                    new CrawlHttpResponse(500, "text/plain", Array.Empty<byte>(), null)));

            Assert.Equal(1, exitCode);
            Assert.Contains("No page could be read, so the gate fails.", error.ToString());
        }

        /// <summary>Proves a gate mode the tool cannot read is refused with the list of modes it can.</summary>
        [Fact]
        public void FailOnUnknownValue_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "sometimes" },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--fail-on takes new, any or none", error.ToString());
        }

        /// <summary>Proves <c>--no-respect-robots</c> reads a page robots.txt disallows, and the default keeps it out.</summary>
        [Fact]
        public void NoRespectRobots_AuditsAPageRobotsDisallows()
        {
            const string Start = "<html lang=\"en\"><head><title>Start</title></head><body><main><h1>Start</h1><a href=\"/hidden\">Hidden</a></main></body></html>";

            StringWriter kept = new StringWriter();
            int keptExit = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "10" },
                kept,
                new StringWriter(),
                RobotsHandler(Start));
            StringWriter read = new StringWriter();
            int readExit = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "10", "--no-respect-robots" },
                read,
                new StringWriter(),
                RobotsHandler(Start));

            Assert.Equal(0, keptExit);
            Assert.Equal(0, readExit);
            Assert.Equal(1, PagesAudited(kept.ToString()));
            Assert.Equal(2, PagesAudited(read.ToString()));
        }

        /// <summary>Proves <c>--no-pages</c> keeps the crawl to the links, so the sitemap's pages are not read.</summary>
        [Fact]
        public void NoPages_SkipsTheSitemapPages()
        {
            const string Start = "<html lang=\"en\"><head><title>Start</title></head><body><main><h1>Start</h1></main></body></html>";

            StringWriter withSitemap = new StringWriter();
            int withExit = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "10" },
                withSitemap,
                new StringWriter(),
                SitemapHandler(Start));
            StringWriter withoutSitemap = new StringWriter();
            int withoutExit = Program.Run(
                new[] { "https://example.com/", "--format", "json", "--fail-under", "10", "--no-pages" },
                withoutSitemap,
                new StringWriter(),
                SitemapHandler(Start));

            Assert.Equal(0, withExit);
            Assert.Equal(0, withoutExit);
            Assert.Equal(2, PagesAudited(withSitemap.ToString()));
            Assert.Equal(1, PagesAudited(withoutSitemap.ToString()));
        }

        /// <summary>Proves a call that omits --delay-ms still paces itself at the 250 ms default, so #860's floor holds without a flag.</summary>
        [Fact]
        public void DelayMs_Omitted_Defaults250()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-under", "10" },
                new StringWriter(),
                error,
                Handler(BrokenPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("250 ms delay between pages", error.ToString());
        }

        /// <summary>Proves a delay above the range is refused with the option name, so a typo cannot pause a run for hours.</summary>
        [Fact]
        public void DelayAboveTheRange_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--delay-ms", "600001" },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--delay-ms", error.ToString());
        }

        /// <summary>Proves a delay that is not a whole number is refused, so the crawl never guesses a pause.</summary>
        [Fact]
        public void DelayNotANumber_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--delay-ms", "fast" },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--delay-ms needs a whole number", error.ToString());
        }

        /// <summary>Proves <c>--user-agent</c> without a value is refused, so no read goes out with an empty agent.</summary>
        [Fact]
        public void UserAgentWithoutValue_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--user-agent" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--user-agent needs a value", error.ToString());
        }

        /// <summary>Proves the usage text names every flag of the documented trial command, so the tools agree.</summary>
        [Fact]
        public void Usage_NamesTheTrialFlags()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "--help" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            string usage = output.ToString();
            Assert.Contains("--pages", usage);
            Assert.Contains("--respect-robots", usage);
            Assert.Contains("--delay-ms", usage);
            Assert.Contains("--user-agent", usage);
            Assert.Contains("--out-dir", usage);
            Assert.Contains("--fail-on", usage);
            Assert.Contains("--format <a,b,...>", usage);
        }

        /// <summary>Reads how many pages the JSON report audited.</summary>
        /// <param name="json">The report.</param>
        /// <returns>The page count.</returns>
        private static int PagesAudited(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return document.RootElement.GetProperty("pagesAudited").GetInt32();
            }
        }

        /// <summary>Answers every path with one page and no robots.txt or sitemap, so a CLI test never touches the network.</summary>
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

        /// <summary>Answers with a robots.txt that disallows <c>/hidden</c> and a page at that path.</summary>
        /// <param name="startPage">The body of every other path.</param>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler RobotsHandler(string startPage)
        {
            const string Hidden = "<html lang=\"en\"><head><title>Hidden</title></head><body><main><h1>Hidden</h1></main></body></html>";
            return (Uri uri, CancellationToken cancellationToken) =>
            {
                if (string.Equals(uri.AbsolutePath, "/robots.txt", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(
                        200,
                        "text/plain",
                        Encoding.UTF8.GetBytes("User-agent: *\nDisallow: /hidden\n"),
                        null));
                }
                if (string.Equals(uri.AbsolutePath, "/sitemap.xml", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
                }

                string html = string.Equals(uri.AbsolutePath, "/hidden", StringComparison.Ordinal) ? Hidden : startPage;
                return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), null));
            };
        }

        /// <summary>Answers with a sitemap that names <c>/about</c>, a page at that path, and no other link.</summary>
        /// <param name="startPage">The body of every other path.</param>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler SitemapHandler(string startPage)
        {
            const string About = "<html lang=\"en\"><head><title>About</title></head><body><main><h1>About</h1></main></body></html>";
            return (Uri uri, CancellationToken cancellationToken) =>
            {
                if (string.Equals(uri.AbsolutePath, "/robots.txt", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
                }
                if (string.Equals(uri.AbsolutePath, "/sitemap.xml", StringComparison.Ordinal))
                {
                    const string Sitemap =
                        "<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset><url><loc>https://example.com/about</loc></url></urlset>";
                    return Task.FromResult(new CrawlHttpResponse(200, "application/xml", Encoding.UTF8.GetBytes(Sitemap), null));
                }

                string html = string.Equals(uri.AbsolutePath, "/about", StringComparison.Ordinal) ? About : startPage;
                return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), null));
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
