// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Cli;
using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    /// <summary>
    /// Covers #856: the CI gate command. Every audit answers from a fake transport, so the tests run offline and prove the
    /// argument checking, the three exit codes, the gate on impact and score, the baseline, the report files and the
    /// byte-for-byte stability of a run.
    /// </summary>
    public class A11yCliTests
    {
        /// <summary>Two images with no alt text, so the page scores 80: two critical findings of weight 10.</summary>
        private const string TwoImagesPage =
            "<html lang=\"en\"><head><title>Two</title></head><body><main><h1>Two</h1><img src=\"a.png\"><img src=\"b.png\"></main></body></html>";

        /// <summary>A page whose only problem is a heading level skipped from h1 to h3, a moderate finding.</summary>
        private const string ModeratePage =
            "<html lang=\"en\"><head><title>Skip</title></head><body><main><h1>Title</h1><h3>Small</h3><p>Words.</p></main></body></html>";

        /// <summary>Proves every value flag lands in its option, so a pipeline can rely on the parse.</summary>
        /// <param name="flag">The flag under test.</param>
        /// <param name="value">The value, or an empty string for a flag without one.</param>
        /// <param name="expected">The option value, as text.</param>
        [Theory]
        [InlineData("--pages", "", "True")]
        [InlineData("--page-url", "https://example.com/b", "https://example.com/b")]
        [InlineData("--url", "https://example.com/b", "https://example.com/b")]
        [InlineData("--url-file", "pages.txt", "pages.txt")]
        [InlineData("--max-pages", "7", "7")]
        [InlineData("--concurrency", "4", "4")]
        [InlineData("--delay-ms", "25", "25")]
        [InlineData("--axe-results", "axe.json", "axe.json")]
        [InlineData("--format", "json", "Json")]
        [InlineData("--out-dir", "out", "out")]
        [InlineData("--fail-on", "serious", "Serious")]
                        [InlineData("--fail-under", "90", "90")]
        [InlineData("--baseline", "baseline.json", "baseline.json")]
        [InlineData("--write-baseline", "new-baseline.json", "new-baseline.json")]
        [InlineData("--respect-robots", "", "True")]
        [InlineData("--user-agent", "Bot/1.0", "Bot/1.0")]
        public void Parse_EachFlag_SetsOption(string flag, string value, string expected)
        {
            string[] args = value.Length == 0
                ? new[] { "https://example.com/", flag }
                : new[] { "https://example.com/", flag, value };

            CliOptions options = CliOptions.Parse(args);

            string? actual;
            switch (flag)
            {
                case "--pages":
                    actual = options.useSitemap.ToString();
                    break;
                case "--page-url":
                case "--url":
                    actual = options.PageUrls[0];
                    break;
                case "--url-file":
                    actual = options.urlFile;
                    break;
                case "--max-pages":
                    actual = options.maxPages.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "--concurrency":
                    actual = options.concurrency.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "--delay-ms":
                    actual = options.delayMs.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "--axe-results":
                    actual = options.AxePaths[0];
                    break;
                case "--format":
                    actual = options.Formats[0].ToString();
                    break;
                case "--out-dir":
                    actual = options.outDirPath;
                    break;
                case "--fail-on":
                    actual = options.failOnImpact.ToString();
                    break;
                case "--fail-under":
                    actual = options.failUnder.ToString();
                    break;
                case "--baseline":
                    actual = options.baselinePath;
                    break;
                case "--write-baseline":
                    actual = options.writeBaselinePath;
                    break;
                case "--respect-robots":
                    actual = options.respectRobots.ToString();
                    break;
                default:
                    actual = options.userAgent;
                    break;
            }

            Assert.Equal(expected, actual);
        }

        /// <summary>Proves an unknown flag is a usage error, so a typo cannot run a different audit.</summary>
        [Fact]
        public void Run_UnknownFlag_Returns2()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/", "--colour" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains("Unknown option '--colour'", error.ToString());
        }

        /// <summary>Proves an impact the gate cannot compare is a usage error, so a misspelt threshold cannot pass everything.</summary>
        [Fact]
        public void Run_FailOnBadValue_Returns2()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "blocker" },
                new StringWriter(),
                error);

                            Assert.Equal(2, exitCode);
            Assert.Contains("--fail-on takes new, any or none", error.ToString());
        }

        /// <summary>Proves two formats without an output folder are a usage error, so a call cannot lose one report.</summary>
        [Fact]
        public void Run_MultipleFormatsWithoutOutDir_Returns2()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--format", "json,md" },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("needs --out-dir", error.ToString());
        }

        /// <summary>Proves a concurrency above the range is a usage error, so a typo cannot flood a site with reads.</summary>
        [Fact]
        public void Run_ConcurrencyAboveTheRange_Returns2()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--concurrency", "17" },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("--concurrency takes 1 to 16" , error.ToString());
        }

        /// <summary>Proves a site with a serious problem fails the build when the gate asks for serious, so CI stops.</summary>
        [Fact]
        public void Run_FailOnSeriousWithSeriousFinding_Returns1()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "serious" },
                new StringWriter(),
                error,
                Handler(TwoImagesPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("fail-on serious", error.ToString());
        }

        /// <summary>Proves a page whose worst problem is moderate passes a gate that fails on serious, so the gate is exact.</summary>
        [Fact]
        public void Run_FailOnSeriousWithOnlyModerate_Returns0()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-on", "serious" },
                new StringWriter(),
                error,
                Handler(ModeratePage));

            Assert.Equal(0, exitCode);
            Assert.Contains("pass (fail-on serious)", error.ToString());
        }

        /// <summary>Proves a call with no gate flag counts the new problems, so a broken site fails the build.</summary>
        [Fact]
        public void Run_NoGateFlags_CountsNewProblems()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/" },
                new StringWriter(),
                error,
                Handler(TwoImagesPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("fail-on new", error.ToString());
        }

        /// <summary>Proves the count threshold fails a run with more problems than it allows, and the summary scores it.</summary>
        [Fact]
        public void Run_FailUnder1WithTwoProblems_Returns1()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--fail-under", "1" },
                new StringWriter(),
                error,
                Handler(TwoImagesPage));

            Assert.Equal(1, exitCode);
            Assert.Contains("score 80", error.ToString());
            Assert.Contains("fail-under 1: fail", error.ToString());
        }

        /// <summary>Proves a baseline of today's problems lets the next run pass, so existing work does not block new work.</summary>
        [Fact]
        public void Baseline_OldFindingSuppressed_Returns0()
        {
            string directory = NewDirectory();
            string baselinePath = Path.Combine(directory, "baseline.json");
            try
            {
                int written = Program.Run(
                    new[] { "https://example.com/", "--write-baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(TwoImagesPage));
                int second = Program.Run(
                    new[] { "https://example.com/", "--fail-on", "serious", "--baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(TwoImagesPage));

                Assert.Equal(1, written);
                Assert.True(File.Exists(baselinePath));
                Assert.Equal(0, second);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves a problem the baseline does not hold still fails the gate, so a regression cannot hide behind it.</summary>
        [Fact]
        public void Baseline_NewFinding_Returns1()
        {
            string directory = NewDirectory();
            string baselinePath = Path.Combine(directory, "baseline.json");
            try
            {
                Program.Run(
                    new[] { "https://example.com/", "--write-baseline", baselinePath },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(TwoImagesPage));

                StringWriter error = new StringWriter();
                int second = Program.Run(
                    new[] { "https://example.com/", "--fail-on", "serious", "--baseline", baselinePath },
                    new StringWriter(),
                    error,
                    Handler("<html lang=\"en\"><head><title>Three</title></head><body><main><h1>Three</h1><img src=\"a.png\"><img src=\"b.png\"><img src=\"c.png\"></main></body></html>"));

                Assert.Equal(1, second);
                Assert.True(error.ToString().Contains("1 new problem", StringComparison.Ordinal), error.ToString());
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves every format writes the same bytes twice over the same site, so a run can be diffed.</summary>
        /// <param name="format">The report format.</param>
        [Theory]
        [InlineData("text")]
        [InlineData("json")]
        [InlineData("html")]
        [InlineData("md")]
        [InlineData("sarif")]
        public void Run_TwiceSameInput_ByteIdenticalOutputs(string format)
        {
            StringWriter first = new StringWriter();
            StringWriter second = new StringWriter();

            Program.Run(
                new[] { "https://example.com/", "--format", format },
                first,
                new StringWriter(),
                Handler(TwoImagesPage));
            Program.Run(
                new[] { "https://example.com/", "--format", format },
                second,
                new StringWriter(),
                Handler(TwoImagesPage));

            Assert.Equal(first.ToString(), second.ToString());
            Assert.True(first.ToString().Length > 0);
        }

        /// <summary>Proves two formats with an output folder write one named file per format, so a pipeline keeps them all.</summary>
        [Fact]
        public void Run_MultipleFormatsWithOutDir_WritesEachFile()
        {
            string directory = NewDirectory();
            try
            {
                int exitCode = Program.Run(
                    new[] { "https://example.com/", "--format", "json,md,sarif", "--out-dir", directory, "--fail-under", "10" },
                    new StringWriter(),
                    new StringWriter(),
                    Handler(TwoImagesPage));

                Assert.Equal(0, exitCode);
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.json")));
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.md")));
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.sarif")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves a URL file adds its pages, so a team can keep the audited pages in one committed file.</summary>
        [Fact]
        public void Run_UrlFile_AuditsTheListedPages()
        {
            string directory = NewDirectory();
            string urlFile = Path.Combine(directory, "pages.txt");
            StringWriter output = new StringWriter();
            try
            {
                File.WriteAllLines(urlFile, new[] { "# the pages we ship", "https://example.com/", "", "https://example.com/about" });

                int exitCode = Program.Run(
                    new[] { "--url-file", urlFile, "--format", "json", "--fail-under", "10" },
                    output,
                    new StringWriter(),
                    Handler(TwoImagesPage));

                Assert.Equal(0, exitCode);
                Assert.Contains("\"pagesAudited\": 2", output.ToString());
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Answers every path with one page, so a CLI test never touches the network.</summary>
        /// <param name="html">The page of the site.</param>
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
