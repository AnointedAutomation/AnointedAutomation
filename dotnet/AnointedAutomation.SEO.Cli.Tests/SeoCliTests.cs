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
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.SEO.Cli.Tests
{
    public sealed class SeoCliTests
    {
        private const string Page =
            "<html lang=\"en\"><head><title>Example pricing, documentation and API reference</title>"
            + "<meta name=\"description\" content=\"Pricing, documentation and the API reference for Example, with guides, limits and worked examples.\">"
            + "<link rel=\"canonical\" href=\"https://example.com/\"><meta name=\"robots\" content=\"index,follow\">"
            + "<meta property=\"og:title\" content=\"Example\"><meta property=\"og:description\" content=\"Pricing and docs.\">"
            + "<meta property=\"og:url\" content=\"https://example.com/\"><meta property=\"og:type\" content=\"website\">"
            + "<meta property=\"og:image\" content=\"https://example.com/og.png\"><meta name=\"twitter:card\" content=\"summary\">"
            + "<link rel=\"alternate\" hreflang=\"en\" href=\"https://example.com/\"></head><body>"
            + "<script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\",\"name\":\"Example\"}</script>"
            + "</body></html>";

        private const string PageDescription =
            "A description that is long enough to be complete: pricing, documentation and the API reference for Example.";

        [Fact]
        public async Task Allow_private_hosts_is_needed_for_a_loopback_target()
        {
            int blockedRequests = 0;
            (StringWriter blockedOutput, StringWriter blockedError) = Writers();
            int blockedExit = await RunAsync(
                new[] { "http://127.0.0.1:3000/", "--quiet" },
                blockedOutput,
                blockedError,
                Client(_ =>
                {
                    blockedRequests += 1;
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }));

            Assert.Equal(SeoCli.Failed, blockedExit);
            Assert.Equal(0, blockedRequests);
            Assert.Equal(string.Empty, blockedError.ToString());

            int allowedRequests = 0;
            (StringWriter allowedOutput, StringWriter allowedError) = Writers();
            int allowedExit = await RunAsync(
                new[] { "http://127.0.0.1:3000/", "--quiet", "--allow-private-hosts" },
                allowedOutput,
                allowedError,
                Client(_ =>
                {
                    allowedRequests += 1;
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }));

            Assert.Equal(SeoCli.Failed, allowedExit);
            Assert.True(allowedRequests > 0);
            Assert.Equal(string.Empty, allowedError.ToString());
        }

        [Fact]
        public async Task An_invalid_fail_under_is_a_usage_error()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--fail-under", "101" }, output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("--fail-under needs a score from 0 to 100.", error.ToString());
        }

        [Fact]
        public async Task An_invalid_timeout_is_a_usage_error()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--timeout", "zero" }, output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("--timeout needs a number of seconds", error.ToString());
        }

        [Fact]
        public async Task An_unknown_option_is_a_usage_error()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--wat" }, output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("Unknown option: --wat", error.ToString());
        }

        [Fact]
        public async Task An_unreachable_page_fails_with_an_error_finding()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(
                new[] { "https://example.com/" },
                output,
                error,
                Client(_ => Answer("down", "text/plain", HttpStatusCode.ServiceUnavailable)));

            Assert.Equal(SeoCli.Failed, exit);
            Assert.Contains("audit.page.unreachable", output.ToString());
            Assert.Contains("(failed)", output.ToString());
        }

        [Fact]
        public async Task A_directory_is_audited_offline()
        {
            string root = Path.Combine(Path.GetTempPath(), "anointed-seo-cli-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "pages"));
                await File.WriteAllTextAsync(Path.Combine(root, "pages", "index.tsx"), "export default function Page() { return null; }");
                Directory.CreateDirectory(Path.Combine(root, "public"));
                await File.WriteAllTextAsync(Path.Combine(root, "public", "robots.txt"), "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n");
                await File.WriteAllTextAsync(Path.Combine(root, "public", "sitemap.xml"), "<?xml version=\"1.0\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><url><loc>https://example.com/</loc></url></urlset>");
                await File.WriteAllTextAsync(Path.Combine(root, "public", "llms.txt"), "# Example\n");
                await File.WriteAllTextAsync(Path.Combine(root, "public", "llms.json"), "{\"title\":\"Example\"}");
                await File.WriteAllTextAsync(Path.Combine(root, "public", "openai.json"), "{\"products\":[]}");

                (StringWriter output, StringWriter error) = Writers();
                int exit = await RunAsync(new[] { root }, output, error);

                Assert.Equal(SeoCli.Passed, exit);
                Assert.Contains("SEO code audit " + root, output.ToString());
                Assert.Contains("Endpoints:", output.ToString());
                Assert.Contains("/", output.ToString());
                Assert.Equal(string.Empty, error.ToString());
            }
            finally
            {
                // The catch records the failure through our logger (AA0006): a cleanup failure is not silently swallowed.
                try
                {
                    Directory.Delete(root, true);
                }
                catch (IOException ex)
                {
                    LogMessage.Warning("SEO CLI test cleanup could not delete the temp folder " + root + ".", ex);
                }
            }
        }

        [Fact]
        public async Task A_missing_directory_is_a_usage_error()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "/pricing" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("The directory does not exist: /pricing", error.ToString());
        }

        [Fact]
        public async Task A_missing_target_is_a_usage_error()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(Array.Empty<string>(), output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("A directory or URL is required.", error.ToString());
            Assert.Equal(string.Empty, output.ToString());
        }

        [Fact]
        public async Task A_readable_audit_prints_the_score_and_passes()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.Passed, exit);
            Assert.Contains("SEO audit https://example.com/", output.ToString());
            Assert.Contains("/100 (passed)", output.ToString());
            Assert.Contains("Resources:", output.ToString());
            Assert.Equal(string.Empty, error.ToString());
        }

        /// <summary>Proves a --concurrency outside 1 to 16 is a usage error with the existing exit code 2.</summary>
        [Fact]
        public async Task BadConcurrency_ExitCode2()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--concurrency", "17" }, output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("--concurrency needs a whole number from 1 to 16.", error.ToString());
        }

        /// <summary>Proves a negative --max-urls is a usage error with the existing exit code 2.</summary>
        [Fact]
        public async Task BadMaxUrls_ExitCode2()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--max-urls", "-1" }, output, error);

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("--max-urls needs a whole number that is 0 or more.", error.ToString());
        }

        /// <summary>Proves --concurrency is parsed into the URL audit's Concurrency.</summary>
        [Fact]
        public void ConcurrencyFlag_Parsed()
        {
            SeoCliOptions options = SeoCli.Parse(new[] { "https://example.com/", "--concurrency", "3" });

            Assert.Equal(3, options.Concurrency);
        }

        /// <summary>Proves --fail-under also applies to pageScoreMin, so one weak page fails the run.</summary>
        [Fact]
        public async Task FailUnderUsesPageScoreMin()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--pages", "--fail-under", "100" }, output, error, Client(PageSite));

            Assert.Equal(SeoCli.Failed, exit);

            (StringWriter secondOutput, StringWriter secondError) = Writers();
            int allowed = await RunAsync(new[] { "https://example.com/", "--pages", "--fail-under", "90" }, secondOutput, secondError, Client(PageSite));

            Assert.Equal(SeoCli.Passed, allowed);
        }

        [Fact]
        public async Task Fail_under_turns_a_passing_audit_into_a_failure()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--fail-under", "100" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.Passed, exit);

            (StringWriter secondOutput, StringWriter secondError) = Writers();
            int stricter = await RunAsync(
                new[] { "https://example.com/", "--fail-under", "100" },
                secondOutput,
                secondError,
                Client(_ => Answer("<html><head></head></html>", "text/html")));

            Assert.Equal(SeoCli.Failed, stricter);
            Assert.Equal(string.Empty, secondError.ToString());
        }

        [Fact]
        public async Task Help_prints_the_usage_and_exits_zero()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "--help" }, output, error);

            Assert.Equal(SeoCli.Passed, exit);
            Assert.Contains("Usage:", output.ToString());
            Assert.Contains("--fail-under", output.ToString());
        }

        /// <summary>Proves the multi-page JSON has the model's top-level fields.</summary>
        [Fact]
        public async Task JsonShape()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--pages", "--json" }, output, error, Client(PageSite));

            Assert.Equal(SeoCli.Passed, exit);
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(output.ToString());
            System.Text.Json.JsonElement root = document.RootElement;
            Assert.True(root.TryGetProperty("url", out _));
            Assert.True(root.TryGetProperty("score", out _));
            Assert.True(root.TryGetProperty("findings", out _));
            Assert.True(root.TryGetProperty("pages", out _));
            Assert.True(root.TryGetProperty("summary", out _));
        }

        [Fact]
        public async Task Json_output_is_a_document_with_the_score_and_findings()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--json" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.Passed, exit);
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(output.ToString());
            Assert.Equal("https://example.com/", document.RootElement.GetProperty("url").GetString());
            Assert.Equal(100, document.RootElement.GetProperty("score").GetInt32());
            Assert.True(document.RootElement.GetProperty("passed").GetBoolean());
            Assert.Equal(0, document.RootElement.GetProperty("findings").GetArrayLength());
        }

        /// <summary>Proves --max-urls is parsed into the URL audit's MaxUrls.</summary>
        [Fact]
        public void MaxUrlsFlag_Parsed()
        {
            SeoCliOptions options = SeoCli.Parse(new[] { "https://example.com/", "--max-urls", "7" });

            Assert.Equal(7, options.MaxUrls);
        }

        /// <summary>Proves --no-links turns the sitemap URL and canonical check off, so its URLs are never requested.</summary>
        [Fact]
        public async Task NoLinksFlag_DisablesStep()
        {
            int withLinks = 0;
            (StringWriter withOutput, StringWriter withError) = Writers();
            int withExit = await RunAsync(new[] { "https://example.com/" }, withOutput, withError, LinkedSite(() => withLinks++));

            Assert.Equal(SeoCli.Passed, withExit);
            Assert.Equal(1, withLinks);

            int withoutLinks = 0;
            (StringWriter withoutOutput, StringWriter withoutError) = Writers();
            int withoutExit = await RunAsync(
                new[] { "https://example.com/", "--no-links" },
                withoutOutput,
                withoutError,
                LinkedSite(() => withoutLinks++));

            Assert.Equal(SeoCli.Passed, withoutExit);
            Assert.Equal(0, withoutLinks);
        }

        [Fact]
        public async Task No_markdown_skips_the_negotiation_request()
        {
            int markdownRequests = 0;
            HttpMessageHandler handler = Client(request =>
            {
                if (request.Headers.TryGetValues("Accept", out System.Collections.Generic.IEnumerable<string>? accept)
                    && string.Join(",", accept).Contains("text/markdown", StringComparison.OrdinalIgnoreCase))
                {
                    markdownRequests++;
                }
                return CompleteSite(request);
            });

            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--no-markdown" }, output, error, handler);

            Assert.Equal(SeoCli.Passed, exit);
            Assert.Equal(0, markdownRequests);
        }

        /// <summary>Proves --pages audits the sitemap pages and prints the multi-page JSON model.</summary>
        [Fact]
        public async Task PagesFlag()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--pages", "--json" }, output, error, Client(PageSite));

            Assert.Equal(SeoCli.Passed, exit);
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(output.ToString());
            Assert.Equal(2, document.RootElement.GetProperty("pages").GetArrayLength());
            Assert.Equal(2, document.RootElement.GetProperty("summary").GetProperty("pagesAudited").GetInt32());
        }

        /// <summary>Proves --pages combined with --page-url is a usage error with exit code 2.</summary>
        [Fact]
        public async Task PagesWithPageUrl_ExitCode2()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(
                new[] { "https://example.com/", "--pages", "--page-url", "https://example.com/one" },
                output,
                error,
                Client(PageSite));

            Assert.Equal(SeoCli.UsageError, exit);
            Assert.Contains("--pages cannot be combined with --page-url or --url-file.", error.ToString());
        }

        /// <summary>Proves repeated --page-url flags switch to list mode and audit each page.</summary>
        [Fact]
        public async Task PageUrlRepeated()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(
                new[] { "https://example.com/", "--page-url", "https://example.com/one", "--page-url", "https://example.com/two", "--json" },
                output,
                error,
                Client(PageSite));

            Assert.Equal(SeoCli.Passed, exit);
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(output.ToString());
            Assert.Equal(2, document.RootElement.GetProperty("pages").GetArrayLength());
        }

        [Fact]
        public async Task Quiet_prints_nothing_and_the_exit_code_carries_the_answer()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "https://example.com/", "--quiet" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.Passed, exit);
            Assert.Equal(string.Empty, output.ToString());
        }

        [Fact]
        public async Task The_audit_subcommand_and_json_flag_are_accepted()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "audit", "https://example.com/", "--json" }, output, error, Client(CompleteSite));

            Assert.Equal(SeoCli.Passed, exit);
            Assert.StartsWith("{", output.ToString());
        }

        [Fact]
        public async Task The_injected_resolver_feeds_the_host_guard()
        {
            int requests = 0;
            (StringWriter output, StringWriter error) = Writers();
            int exit = await SeoCli.RunAsync(
                new[] { "https://example.com/", "--json" },
                output,
                error,
                Client(_ =>
                {
                    requests += 1;
                    return CompleteSite(new HttpRequestMessage(HttpMethod.Get, "https://example.com/"));
                }),
                (host, token) => Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("10.0.0.5") }));

            Assert.Equal(SeoCli.Failed, exit);
            Assert.Equal(0, requests);
            Assert.Contains("audit.fetch.blocked", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves --url-file reads one URL per line and ignores comments and blank lines.</summary>
        [Fact]
        public async Task UrlFileWithComments()
        {
            string file = Path.Combine(Path.GetTempPath(), "anointed-seo-pages-" + Guid.NewGuid().ToString("N") + ".txt");
            await File.WriteAllTextAsync(file, "# the pages\n\nhttps://example.com/one\nhttps://example.com/two\n");
            try
            {
                (StringWriter output, StringWriter error) = Writers();
                int exit = await RunAsync(new[] { "https://example.com/", "--url-file", file, "--json" }, output, error, Client(PageSite));

                Assert.Equal(SeoCli.Passed, exit);
                using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(output.ToString());
                Assert.Equal(2, document.RootElement.GetProperty("pages").GetArrayLength());
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Fact]
        public async Task Version_prints_a_version_and_exits_zero()
        {
            (StringWriter output, StringWriter error) = Writers();
            int exit = await RunAsync(new[] { "--version" }, output, error);

            Assert.Equal(SeoCli.Passed, exit);
            Assert.Matches(@"^\d+\.\d+\.\d+", output.ToString().Trim());
        }

        private static HttpResponseMessage Answer(string body, string contentType = "text/plain; charset=utf-8", HttpStatusCode status = HttpStatusCode.OK)
        {
            StringContent content = new StringContent(body, Encoding.UTF8);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            return new HttpResponseMessage(status) { Content = content };
        }

        private static string AuditPage(string title, string canonical)
        {
            return "<html lang=\"en\"><head><title>" + title + "</title>"
                + "<meta name=\"description\" content=\"" + PageDescription + "\">"
                + "<link rel=\"canonical\" href=\"" + canonical + "\">"
                + "<meta name=\"robots\" content=\"index,follow\">"
                + "<meta property=\"og:title\" content=\"Example\"><meta property=\"og:description\" content=\"Pricing and docs.\">"
                + "<meta property=\"og:image\" content=\"https://example.com/og.png\"><meta name=\"twitter:card\" content=\"summary\">"
                + "</head><body><script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebPage\"}</script></body></html>";
        }

        private static HttpMessageHandler Client(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            return new StubHandler(respond);
        }

        private static HttpResponseMessage CompleteSite(HttpRequestMessage request)
        {
            Uri? requestUri = request.RequestUri;
            Assert.NotNull(requestUri);
            string path = requestUri.AbsolutePath;
            bool markdown = request.Headers.TryGetValues("Accept", out System.Collections.Generic.IEnumerable<string>? accept)
                && string.Join(",", accept).Contains("text/markdown", StringComparison.OrdinalIgnoreCase);
            if (string.Equals(path, "/", StringComparison.Ordinal) || path.Length == 0)
            {
                return HomePage(markdown);
            }
            switch (path)
            {
                case "/robots.txt":
                    return Answer("User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n");
                case "/sitemap.xml":
                    return Answer("<?xml version=\"1.0\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><url><loc>https://example.com/</loc></url></urlset>", "application/xml");
                case "/llms.txt":
                    return Answer("# Example\n\n> Pricing and docs.\n");
                case "/llms.json":
                    return Answer("{\"title\":\"Example\"}", "application/json");
                case "/openai.json":
                    return Answer("{\"products\":[]}", "application/json");
                default:
                    return Answer("not found", "text/plain", HttpStatusCode.NotFound);
            }
        }

        private static HttpResponseMessage HomePage(bool markdown)
        {
            HttpResponseMessage answer = markdown ? Answer("# Example\n", "text/markdown; charset=utf-8") : Answer(Page, "text/html; charset=utf-8");
            if (markdown)
            {
                answer.Headers.Add("Vary", "Accept");
            }
            return answer;
        }

        /// <summary>A complete site whose sitemap names one extra page, so the link check is observable.</summary>
        private static HttpMessageHandler LinkedSite(Action onChecked)
        {
            return Client(request =>
            {
                string path = request.RequestUri == null ? string.Empty : request.RequestUri.AbsolutePath;
                if (string.Equals(path, "/checked", StringComparison.Ordinal))
                {
                    onChecked();
                    return Answer("<html><head></head></html>", "text/html");
                }
                if (string.Equals(path, "/sitemap.xml", StringComparison.Ordinal))
                {
                    return Answer(
                        "<?xml version=\"1.0\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><url><loc>https://example.com/checked</loc></url></urlset>",
                        "application/xml");
                }
                return CompleteSite(request);
            });
        }

        private static HttpResponseMessage PageSite(HttpRequestMessage request)
        {
            string path = request.RequestUri == null ? string.Empty : request.RequestUri.AbsolutePath;
            if (string.Equals(path, "/sitemap.xml", StringComparison.Ordinal))
            {
                return Answer(
                    "<?xml version=\"1.0\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">"
                        + "<url><loc>https://example.com/one</loc></url><url><loc>https://example.com/two</loc></url></urlset>",
                    "application/xml");
            }
            if (string.Equals(path, "/one", StringComparison.Ordinal))
            {
                return Answer(AuditPage("A complete page title for the first page", "https://example.com/one"), "text/html");
            }
            if (string.Equals(path, "/two", StringComparison.Ordinal))
            {
                return Answer(AuditPage(new string('a', 62), "https://example.com/two"), "text/html");
            }
            return CompleteSite(request);
        }

        private static Task<IReadOnlyList<IPAddress>> PublicResolver(string host, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("93.184.216.34") });
        }

        /// <summary>Runs the CLI with a stub resolver that answers a public address, so no test needs real DNS.</summary>
        private static Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, HttpMessageHandler? handler = null)
        {
            return SeoCli.RunAsync(args, output, error, handler, PublicResolver);
        }

        private static (StringWriter Out, StringWriter Error) Writers()
        {
            return (new StringWriter(), new StringWriter());
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

            internal StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
            {
                _respond = respond;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(_respond(request));
            }
        }
    }
}
