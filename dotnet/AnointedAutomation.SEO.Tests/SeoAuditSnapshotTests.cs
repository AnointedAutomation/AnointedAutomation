// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public class SeoAuditSnapshotTests
    {
        /// <summary>Proves the readable and JSON reports of a fixed audit are byte identical to the committed snapshot.</summary>
        [Fact]
        public async Task ToText_And_ToJson_UnchangedAfterRefactor()
        {
            SeoAuditResult result = await RunAsync();

            string text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "seo-audit-snapshot.txt"));
            string json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "seo-audit-snapshot.json"));

            Assert.Equal(text, result.ToText());
            Assert.Equal(json, result.ToJson());
        }

        /// <summary>Runs the fixed audit the snapshot was taken from: one page and a 404 for every other path.</summary>
        internal static async Task<SeoAuditResult> RunAsync()
        {
            SeoAuditOptions options = new SeoAuditOptions
            {
                CheckLinks = false,
                CheckMarkdown = false,
                Handler = new SnapshotHandler(),
                ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new List<IPAddress> { IPAddress.Parse("93.184.216.34") }),
            };
            return await SeoAudit.CheckAsync("https://example.com/", options);
        }

        private sealed class SnapshotHandler : HttpMessageHandler
        {
            private const string Page = "<html lang=\"en\"><head><title>A complete page title for the snapshot</title>"
                + "<meta name=\"description\" content=\"A description that is long enough to read well in a search result.\">"
                + "<link rel=\"canonical\" href=\"https://example.com/\"></head><body><h1>Snapshot</h1></body></html>";

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string url = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                if (string.Equals(url, "https://example.com/", StringComparison.Ordinal))
                {
                    HttpResponseMessage page = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(Page, Encoding.UTF8, "text/html"),
                        RequestMessage = request,
                    };
                    return Task.FromResult(page);
                }
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
            }
        }
    }
}
