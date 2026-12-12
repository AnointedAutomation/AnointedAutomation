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
    /// Covers #997: one crawl writes every format the call asks for, so the JSON, the Markdown and the HTML report of a
    /// run describe the same pages and the site is read once. Every audit test answers from a fake transport that counts
    /// the requests, so the tests run offline and can show how many crawls a run made.
    /// </summary>
    public class OneRunManyFormatsTests
    {
        /// <summary>A page that fails two rules, so every report has something to list.</summary>
        private const string BrokenPage =
            "<html lang=\"en\"><head><title>Broken</title></head><body><main><img src=\"a.png\"><form><input type=\"text\" name=\"n\"></form></main></body></html>";

        /// <summary>
        /// Proves one run with three formats sends the requests of one crawl, so a caller never pays three times the load
        /// on a site the tool does not own.
        /// </summary>
        [Fact]
        public void ThreeFormats_CrawlTheSiteOnce()
        {
            string directory = NewDirectory();
            try
            {
                CountingSite threeFormats = new CountingSite();
                int exitCode = Run(
                    threeFormats,
                    "https://example.com/",
                    "--format", "json,md,html",
                    "--out-dir", directory,
                    "--delay-ms", "0",
                    "--fail-under", "10");
                CountingSite oneFormat = new CountingSite();
                int oneFormatExit = Run(
                    oneFormat,
                    "https://example.com/",
                    "--format", "json",
                    "--delay-ms", "0",
                    "--fail-under", "10");

                Assert.Equal(0, exitCode);
                Assert.Equal(0, oneFormatExit);
                Assert.Equal(4, oneFormat.Requests);
                Assert.Equal(oneFormat.Requests, threeFormats.Requests);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves <c>--out-dir</c> holds the three files the issue names, so one folder describes one run.</summary>
        [Fact]
        public void ThreeFormats_WriteTheNamedFiles()
        {
            string directory = NewDirectory();
            try
            {
                int exitCode = Run(
                    new CountingSite(),
                    "https://example.com/",
                    "--format", "json,md,html",
                    "--out-dir", directory,
                    "--delay-ms", "0",
                    "--fail-under", "10");

                Assert.Equal(0, exitCode);
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.json")));
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.md")));
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.html")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// Proves the three reports of one run describe the same pages: the JSON counts the two pages the crawl read, and
        /// the Markdown and the HTML name the sitemap page, so the formats cannot drift apart.
        /// </summary>
        [Fact]
        public void ThreeFormats_DescribeTheSamePages()
        {
            string directory = NewDirectory();
            try
            {
                int exitCode = Run(
                    new CountingSite(),
                    "https://example.com/",
                    "--format", "json,md,html",
                    "--out-dir", directory,
                    "--delay-ms", "0",
                    "--fail-under", "10");

                Assert.Equal(0, exitCode);
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "a11y-report.json"))))
                {
                    Assert.Equal(2, document.RootElement.GetProperty("pagesAudited").GetInt32());
                }

                Assert.Contains("https://example.com/about", File.ReadAllText(Path.Combine(directory, "a11y-report.md")));
                Assert.Contains("https://example.com/about", File.ReadAllText(Path.Combine(directory, "a11y-report.html")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves one format into <c>--out-dir</c> writes one file, so the folder holds what the call asked for.</summary>
        [Fact]
        public void OneFormat_WritesOnlyThatFile()
        {
            string directory = NewDirectory();
            try
            {
                int exitCode = Run(
                    new CountingSite(),
                    "https://example.com/",
                    "--format", "md",
                    "--out-dir", directory,
                    "--delay-ms", "0",
                    "--fail-under", "10");

                Assert.Equal(0, exitCode);
                Assert.True(File.Exists(Path.Combine(directory, "a11y-report.md")));
                Assert.False(File.Exists(Path.Combine(directory, "a11y-report.json")));
                Assert.False(File.Exists(Path.Combine(directory, "a11y-report.html")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves <c>--out-dir</c> creates a folder that does not exist, so one call writes a run's reports.</summary>
        [Fact]
        public void OutDir_IsCreatedWhenMissing()
        {
            string directory = NewDirectory();
            string outDir = Path.Combine(directory, "reports", "site");
            try
            {
                int exitCode = Run(
                    new CountingSite(),
                    "https://example.com/",
                    "--format", "json,md,html",
                    "--out-dir", outDir,
                    "--delay-ms", "0",
                    "--fail-under", "10");

                Assert.Equal(0, exitCode);
                Assert.True(File.Exists(Path.Combine(outDir, "a11y-report.json")));
                Assert.True(File.Exists(Path.Combine(outDir, "a11y-report.md")));
                Assert.True(File.Exists(Path.Combine(outDir, "a11y-report.html")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Runs one audit over a counting transport and answers with the exit code.</summary>
        /// <param name="site">The transport to count with. Not null.</param>
        /// <param name="args">The arguments of the call.</param>
        /// <returns>The exit code.</returns>
        private static int Run(CountingSite site, params string[] args)
        {
            return Program.Run(args, new StringWriter(), new StringWriter(), site.Handler());
        }

        /// <summary>Creates an empty temporary directory for a test's files.</summary>
        /// <returns>The directory path.</returns>
        private static string NewDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "a11y-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        /// <summary>
        /// Answers a site whose sitemap adds one page, and counts every request, so a test can show how many crawls a run
        /// made: one crawl of this site sends four requests (robots.txt, the sitemap, the start page and the page).
        /// </summary>
        private sealed class CountingSite
        {
            private int _requests;

            /// <summary>How many requests the transport answered.</summary>
            internal int Requests
            {
                get { return Volatile.Read(ref _requests); }
            }

            /// <summary>Answers every path of the site and counts the request before it answers.</summary>
            /// <returns>The transport.</returns>
            internal CrawlHttpHandler Handler()
            {
                const string About = "<html lang=\"en\"><head><title>About</title></head><body><main><h1>About</h1></main></body></html>";
                return (Uri uri, CancellationToken cancellationToken) =>
                {
                    Interlocked.Increment(ref _requests);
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

                    string html = string.Equals(uri.AbsolutePath, "/about", StringComparison.Ordinal) ? About : BrokenPage;
                    return Task.FromResult(new CrawlHttpResponse(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), null));
                };
            }
        }
    }
}
