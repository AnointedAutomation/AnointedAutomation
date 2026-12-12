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
    /// Covers #854 in the CLI: <c>--axe-results</c> merges the JSON an axe run wrote, and a malformed file stops the call
    /// with exit code 2 and a message that names the file, instead of reading as a clean audit.
    /// </summary>
    public class AxeFlagTests
    {
        /// <summary>A page that passes every native rule, so the imported finding is the only problem.</summary>
        private const string GoodPage =
            "<html lang=\"en\"><head><title>Good</title></head><body><main><h1>Good</h1></main></body></html>";

        /// <summary>Proves a malformed axe results file fails with exit code 2 and names the file, so a typo cannot pass.</summary>
        [Fact]
        public void MalformedFile_Exit2()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--axe-results", Fixture("malformed.json") },
                new StringWriter(),
                error);

            Assert.Equal(2, exitCode);
            Assert.Contains("malformed.json", error.ToString());
            Assert.Contains("line ", error.ToString());
        }

        /// <summary>Proves a valid axe results file puts its finding in the JSON report, so a rendered-only failure appears once.</summary>
        [Fact]
        public void ValidFile_FindingInJson()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(
                new[] { "https://example.com/", "--axe-results", Fixture("single.json"), "--format", "json", "--fail-under", "10" },
                output,
                new StringWriter(),
                Handler(GoodPage));

            Assert.Equal(0, exitCode);
            using (JsonDocument document = JsonDocument.Parse(output.ToString()))
            {
                bool found = false;
                foreach (JsonElement page in document.RootElement.GetProperty("pages").EnumerateArray())
                {
                    foreach (JsonElement finding in page.GetProperty("findings").EnumerateArray())
                    {
                        if (string.Equals(finding.GetProperty("ruleId").GetString(), "axe/color-contrast", StringComparison.Ordinal))
                        {
                            found = true;
                            Assert.Equal("axe", finding.GetProperty("source").GetString());
                        }
                    }
                }

                Assert.True(found, "The JSON report has no imported axe/color-contrast finding.");
            }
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

        /// <summary>Finds one axe fixture in the test output.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The path.</returns>
        /// <exception cref="InvalidOperationException">The build did not copy the fixture.</exception>
        private static string Fixture(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "fixtures", "axe", name);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The axe fixture was not copied to the test output: " + path);
            }

            return path;
        }
    }
}
