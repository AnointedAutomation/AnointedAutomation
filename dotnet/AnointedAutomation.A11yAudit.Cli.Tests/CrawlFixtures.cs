// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit.Cli;
using AnointedAutomation.A11yAudit.Crawl;
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    internal static class CrawlFixtures
    {
        /// <summary>A page that fails two rules, so every report has something to list.</summary>
        internal const string BrokenPage =
            "<html lang=\"en\"><head><title>Broken</title></head><body><main><img src=\"a.png\"><form><input type=\"text\" name=\"n\"></form></main></body></html>";

        /// <summary>Answers every path with one page, so a CLI test never touches the network.</summary>
        /// <param name="html">The page body of the site.</param>
        /// <returns>The transport.</returns>
        internal static CrawlHttpHandler Handler(string html)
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
        internal static string NewDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "a11y-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
