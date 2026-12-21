// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Linq;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public sealed class RepositoryAuditTests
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

        [Fact]
        public void An_html_page_over_the_file_cap_is_warned_and_skipped()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", "<html><head></head><body>" + new string('x', 4000001) + "</body></html>");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.file.over_cap", StringComparison.Ordinal)
                && string.Equals(finding.Page, "public/index.html", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "meta.title.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void An_invalid_sitemap_and_jsonld_are_errors()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">{not json}</script></body></html>");
            repo.Write("public/sitemap.xml", "not xml");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "jsonld.block.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.False(result.Report.Passed);
        }

        [Fact]
        public void A_directory_in_place_of_a_file_is_reported_as_unreadable()
        {
            using TempRepo repo = new TempRepo();
            Directory.CreateDirectory(Path.Combine(repo.Root, "robots.txt"));
            SeoReport report = new SeoReport();

            bool read = RepositoryAudit.TryReadFile(Path.Combine(repo.Root, "robots.txt"), "/robots.txt", 100, report, out string? text);

            Assert.False(read);
            Assert.Null(text);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "repository.file.unreadable", StringComparison.Ordinal));
        }

        [Fact]
        public void A_file_exactly_at_the_cap_is_read_and_one_byte_over_is_not()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("llms.txt", "0123456789");
            SeoReport report = new SeoReport();

            bool atCap = RepositoryAudit.TryReadFile(Path.Combine(repo.Root, "llms.txt"), "/llms.txt", 10, report, out string? whole);
            bool overCap = RepositoryAudit.TryReadFile(Path.Combine(repo.Root, "llms.txt"), "/llms.txt", 9, report, out string? cut);

            Assert.True(atCap);
            Assert.Equal("0123456789", whole);
            Assert.False(overCap);
            Assert.Null(cut);
            SeoFinding finding = Assert.Single(report.Findings);
            Assert.Equal("audit.file.over_cap", finding.Code);
            Assert.Equal(SeoSeverity.Warning, finding.Severity);
        }

        [Fact]
        public void A_missing_directory_is_rejected()
        {
            Assert.Throws<DirectoryNotFoundException>(() => RepositoryAudit.Check(Path.Combine(Path.GetTempPath(), "anointed-seo-missing-" + Guid.NewGuid().ToString("N"))));
            Assert.Throws<ArgumentException>(() => RepositoryAudit.Check(" "));
        }

        [Fact]
        public void A_missing_file_is_reported_as_unreadable_with_the_error()
        {
            using TempRepo repo = new TempRepo();
            SeoReport report = new SeoReport();

            bool read = RepositoryAudit.TryReadFile(Path.Combine(repo.Root, "gone.txt"), "/gone.txt", 100, report, out string? text);

            Assert.False(read);
            Assert.Null(text);
            SeoFinding finding = Assert.Single(report.Findings);
            Assert.Equal("repository.file.unreadable", finding.Code);
            Assert.Equal(SeoSeverity.Warning, finding.Severity);
            Assert.Equal("/gone.txt", finding.Page);
            Assert.Contains("gone.txt", finding.Message, StringComparison.Ordinal);
            Assert.True(finding.Message.Length > "The audit could not read /gone.txt: ".Length);
        }

        [Fact]
        public void A_sitemap_over_the_protocol_cap_is_warned_not_invalid()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", PageFor("/"));
            string sitemap = Path.Combine(repo.Root, "public", "sitemap.xml");
            using (FileStream stream = new FileStream(sitemap, FileMode.Create, FileAccess.Write))
            {
                stream.SetLength(AnointedAutomation.SEO.Sitemaps.SitemapBuilder.ProtocolMaxBytes + 1L);
            }

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.file.over_cap", StringComparison.Ordinal)
                && finding.Severity == SeoSeverity.Warning
                && string.Equals(finding.Page, "/sitemap.xml", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.invalid", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.route.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void A_top_level_jsonld_array_is_valid()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">[{\"@context\":\"https://schema.org\",\"@type\":\"Organization\",\"name\":\"Example\"},{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\",\"name\":\"Example\"}]</script></body></html>");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "jsonld.block.invalid", StringComparison.Ordinal));
        }

        [Fact]
        public void It_maps_routes_from_every_supported_convention()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("app/(marketing)/pricing/page.tsx", "export default function Page() { return null; }");
            repo.Write("app/blog/[slug]/page.tsx", "export default function Page() { return null; }");
            repo.Write("app/api/health/route.ts", "export function GET() { return new Response('ok'); }");
            repo.Write("pages/about.tsx", "export default function Page() { return null; }");
            repo.Write("pages/api/contact.ts", "export default function handler() {}");
            repo.Write("pages/team.vue", "<template><div /></template>");
            repo.Write("src/routes/docs/+page.svelte", "<h1>Docs</h1>");
            repo.Write("src/pages/guides/[slug].astro", "<h1>Guide</h1>");
            repo.Write("src/App.tsx", "<Routes><Route path=\"/checkout\" element={<Checkout />} /></Routes>");
            repo.Write("src/routes.ts", "export const routes = [{ path: '/faq', element: null }];");
            repo.Write("public/index.html", Page);
            repo.Write("public/robots.txt", "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n");
            repo.Write("public/sitemap.xml", "<?xml version=\"1.0\"?><sitemapindex xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><sitemap><loc>https://example.com/sitemap-pages.xml</loc></sitemap></sitemapindex>");
            repo.Write("public/sitemap-pages.xml", "<?xml version=\"1.0\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><url><loc>https://example.com/</loc></url><url><loc>https://example.com/pricing</loc></url><url><loc>https://example.com/about</loc></url><url><loc>https://example.com/docs</loc></url><url><loc>https://example.com/checkout</loc></url><url><loc>https://example.com/faq</loc></url></urlset>");
            repo.Write("public/llms.txt", "# Example\n\n> Pricing and docs.\n");
            repo.Write("public/llms.json", "{\"title\":\"Example\"}");
            repo.Write("public/openai.json", "{\"products\":[]}");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            AssertPageRoutes(result);
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/docs", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "sveltekit", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/guides/:slug", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "astro", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/checkout", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "router-config", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/faq", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "router-config", StringComparison.Ordinal));

            SeoFinding missing = Assert.Single(result.Report.Findings);
            Assert.Equal("sitemap.route.missing", missing.Code);
            Assert.Equal("/team", missing.Page);
            Assert.True(result.Report.Passed);
            Assert.Equal(92, result.Report.Score);
        }

        [Fact]
        public void It_maps_vite_react_router_tanstack_and_remix_routes()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("apps/web/vite.config.ts", "export default {};");
            repo.Write("apps/web/index.html", PageFor("/"));
            repo.Write("apps/web/about/index.html", PageFor("/about"));
            repo.Write("apps/web/public/contact.html", PageFor("/contact.html"));
            repo.Write("apps/plain/package.json", "{\"devDependencies\":{\"vite\":\"^7.0.0\"}}");
            repo.Write("apps/plain/index.html", PageFor("/"));
            repo.Write("apps/plain/docs/index.html", PageFor("/docs"));
            repo.Write("src/router/index.tsx", "createBrowserRouter([{ path: '/dashboard', element: null }, { path: 'settings', element: null }]);");
            repo.Write("src/App.tsx", "const icon = { path: '/not-a-route' }; export default function App() { return null; }");
            repo.Write("src/routes/posts.$postId.tsx", "export const Route = createFileRoute('/posts/$postId')({ component: Post });");
            repo.Write("app/routes/account.tsx", "export default function Account() { return null; }");
            repo.Write("app/routes/help.$topic.tsx", "export default function Help() { return null; }");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/about", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/contact.html", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/docs", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/dashboard", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "router-config", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/settings", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "router-config", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/posts/:postId", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "router-config", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/not-a-route", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/account", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "remix", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/help/:topic", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "remix", StringComparison.Ordinal));
        }

        [Fact]
        public void Missing_agent_files_are_reported_without_failing_the_audit()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("pages/index.tsx", "export default function Page() { return null; }");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "repository.robots.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "repository.sitemap.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "repository.llms.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "repository.llms-json.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "repository.feed.missing", StringComparison.Ordinal));
            Assert.True(result.Report.Passed);
        }

        [Fact]
        public void The_json_output_lists_the_endpoints_and_resources()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("app/page.tsx", "export default function Page() { return null; }");
            repo.Write("public/robots.txt", "User-agent: *\n");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(result.ToJson());

            Assert.Equal(repo.Root, document.RootElement.GetProperty("root").GetString());
            Assert.Equal(1, document.RootElement.GetProperty("endpoints").GetArrayLength());
            Assert.Equal("/", document.RootElement.GetProperty("endpoints")[0].GetProperty("path").GetString());
            Assert.Contains(document.RootElement.GetProperty("resources").EnumerateArray(), resource => string.Equals(resource.GetProperty("path").GetString(), "/robots.txt", StringComparison.Ordinal) && resource.GetProperty("found").GetBoolean());
            Assert.Contains(document.RootElement.GetProperty("findings").EnumerateArray(), finding => string.Equals(finding.GetProperty("code").GetString(), "repository.sitemap.missing", StringComparison.Ordinal));
        }

        private static void AssertPageRoutes(RepositoryAuditResult result)
        {
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/", StringComparison.Ordinal) && string.Equals(endpoint.Kind, "page", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "html", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/pricing", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "next-app", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/blog/:slug", StringComparison.Ordinal) && string.Equals(endpoint.Kind, "page", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/api/health", StringComparison.Ordinal) && string.Equals(endpoint.Kind, "api", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/about", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "next-pages", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/api/contact", StringComparison.Ordinal) && string.Equals(endpoint.Kind, "api", StringComparison.Ordinal));
            Assert.Contains(result.Endpoints, endpoint => string.Equals(endpoint.Path, "/team", StringComparison.Ordinal) && string.Equals(endpoint.Framework, "nuxt", StringComparison.Ordinal));
        }

        private static string PageFor(string path)
        {
            return Page.Replace("https://example.com/", "https://example.com" + (string.Equals(path, "/", StringComparison.Ordinal) ? "/" : path), StringComparison.Ordinal);
        }

        private sealed class TempRepo : IDisposable
        {
            internal TempRepo()
            {
                Root = Path.Combine(Path.GetTempPath(), "anointed-seo-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Root);
            }

            internal string Root { get; }

            public void Dispose()
            {
                Directory.Delete(Root, true);
            }

            internal void Write(string relative, string content)
            {
                string path = Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
                string? directory = Path.GetDirectoryName(path);
                Assert.NotNull(directory);
                Directory.CreateDirectory(directory);
                File.WriteAllText(path, content);
            }
        }
    }
}
