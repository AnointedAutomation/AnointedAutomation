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

using static AnointedAutomation.A11yAudit.Cli.Tests.CrawlFixtures;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    /// <summary>
    /// Covers #856 flag gaps: --page-url/--url-file aliases, --out, --concurrency, impact fail-on modes, and deterministic output.
    /// Each test proves one CLI contract the gate depends on.
    /// </summary>
    public class Issue856FlagTests
    {
        /// <summary>A page with one serious finding (missing lang is serious) and no critical findings.</summary>
        private const string SeriousOnlyPage =
            "<html><head><title>Bad</title></head><body><main><h1>Hello</h1><img src=\"a.png\" alt=\"A\"></main></body></html>";













        /// <summary>Proves a baseline suppresses an old finding and a new finding still fails the gate.</summary>
        [Fact]
        public void Baseline_SuppressesOldFinding_FailsOnNewOne()
        {
            string directory = NewDirectory();
            string baselinePath = Path.Combine(directory, "baseline.json");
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
                    Handler(SeriousOnlyPage));

                Assert.Equal(1, first);
                Assert.Equal(1, second);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
        /// <summary>Proves a bad --concurrency value returns exit code 2.</summary>
        [Fact]
        public void ConcurrencyBadValue_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--concurrency", "0" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--concurrency", error.ToString());
        }
        /// <summary>Proves --concurrency is accepted as a CLI option for compatibility with the issue contract.</summary>
        [Fact]
        public void Concurrency_IsAccepted()
        {
            int exitCode = Program.Run(
                new[] { "https://example.com/", "--concurrency", "4", "--fail-under", "100" },
                new StringWriter(),
                new StringWriter(),
                Handler(BrokenPage));

            Assert.Equal(0, exitCode);
        }
        /// <summary>Proves a bad --fail-on value returns exit code 2 with a clear message.</summary>
        [Fact]
        public void FailOnBadValue_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--fail-on", "urgent" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--fail-on", error.ToString());
        }
        /// <summary>Proves --fail-on critical passes when only a serious finding exists, so the threshold is by impact.</summary>
        [Fact]
        public void FailOnCritical_WithOnlySeriousFinding_ReturnsZero()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "critical" },
                new StringWriter(),
                error,
                Handler(SeriousOnlyPage));

            Assert.Equal(0, exitCode);
            Assert.Contains("fail-on critical", error.ToString());
        }
        /// <summary>Proves --fail-on serious exits 1 when a serious finding exists, so CI can gate on severity.</summary>
        [Fact]
        public void FailOnSerious_WithSeriousFinding_ReturnsOne()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "serious" },
                new StringWriter(),
                error,
                Handler(SeriousOnlyPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("fail-on serious", error.ToString());
        }
        /// <summary>Proves --fail-under above the accepted range is refused with exit code 2.</summary>
        [Fact]
        public void FailUnderAboveMax_ReturnsTwo()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--fail-under", "100001" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--fail-under", error.ToString());
        }
        /// <summary>Proves two runs on the same input produce byte-identical JSON output, so reports are deterministic.</summary>
        [Fact]
        public void Json_TwoRuns_ByteIdentical()
        {
            string first = RunJson();
            string second = RunJson();

            Assert.Equal(first, second);
        }
        /// <summary>Proves --out is accepted as an alias for --output.</summary>
        [Fact]
        public void Out_WritesTheReport()
        {
            string directory = NewDirectory();
            string reportPath = Path.Combine(directory, "report.json");
            try
            {
                int exitCode = Program.Run(
                    new[] { "https://example.com/", "--format", "json", "--out", reportPath, "--fail-under", "100" },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(BrokenPage));

                Assert.Equal(0, exitCode);
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(reportPath)))
                {
                    Assert.Equal(1, document.RootElement.GetProperty("pagesAudited").GetInt32());
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
        /// <summary>Proves --page-url adds an extra page to audit, matching the issue flag name.</summary>
        [Fact]
        public void PageUrl_AddsAPage()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--page-url", "https://example.com/extra", "--format", "json", "--fail-under", "100" },
                output,
                new StringWriter(),
                TwoPageHandler());

            Assert.Equal(0, exitCode);
            using (JsonDocument document = JsonDocument.Parse(output.ToString()))
            {
                Assert.Equal(2, document.RootElement.GetProperty("pagesAudited").GetInt32());
            }
        }
        /// <summary>Proves two runs on the same input produce byte-identical SARIF output.</summary>
        [Fact]
        public void Sarif_TwoRuns_ByteIdentical()
        {
            string first = RunFormat("sarif");
            string second = RunFormat("sarif");

            Assert.Equal(first, second);
        }
        /// <summary>Proves --url-file reads page URLs from a file, one per line, ignoring blanks and comments.</summary>
        [Fact]
        public void UrlFile_AddsPages()
        {
            string directory = NewDirectory();
            string file = Path.Combine(directory, "urls.txt");
            File.WriteAllText(file, "# comment\nhttps://example.com/extra\n\n");
            StringWriter output = new StringWriter();
            try
            {
                int exitCode = Program.Run(
                    new[] { "https://example.com/", "--url-file", file, "--format", "json", "--fail-under", "100" },
                    output,
                    new StringWriter(),
                    TwoPageHandler());

                Assert.Equal(0, exitCode);
                using (JsonDocument document = JsonDocument.Parse(output.ToString()))
                {
                    Assert.Equal(2, document.RootElement.GetProperty("pagesAudited").GetInt32());
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
        /// <summary>Runs the CLI and returns report output for a format.</summary>
        /// <param name="format">The format name.</param>
        /// <returns>The report text.</returns>
        private static string RunFormat(string format)
        {
            StringWriter output = new StringWriter();
            int exitCode = Program.Run(
                new[] { "https://example.com/", "--format", format, "--fail-under", "100" },
                output,
                new StringWriter(),
                Handler(BrokenPage));
            Assert.Equal(0, exitCode);
            return output.ToString();
        }

        /// <summary>Runs the CLI and returns JSON output.</summary>
        /// <returns>The JSON report.</returns>
        private static string RunJson()
        {
            return RunFormat("json");
        }

        /// <summary>Answers the start page and one extra page.</summary>
        /// <returns>The transport.</returns>
        private static CrawlHttpHandler TwoPageHandler()
        {
            string home = "<html lang=\"en\"><head><title>Home</title></head><body><main><h1>Home</h1></main></body></html>";
            return (Uri uri, CancellationToken cancellationToken) =>
            {
                if (string.Equals(uri.AbsolutePath, "/robots.txt", StringComparison.Ordinal)
                    || string.Equals(uri.AbsolutePath, "/sitemap.xml", StringComparison.Ordinal))
                {
                    return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
                }

                return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(home), null));
            };
        }
    }
}
