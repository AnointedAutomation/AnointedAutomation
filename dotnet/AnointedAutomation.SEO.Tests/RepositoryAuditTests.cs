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

            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/" && endpoint.Kind == "page" && endpoint.Framework == "html");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/pricing" && endpoint.Framework == "next-app");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/blog/:slug" && endpoint.Kind == "page");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/api/health" && endpoint.Kind == "api");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/about" && endpoint.Framework == "next-pages");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/api/contact" && endpoint.Kind == "api");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/team" && endpoint.Framework == "nuxt");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/docs" && endpoint.Framework == "sveltekit");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/guides/:slug" && endpoint.Framework == "astro");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/checkout" && endpoint.Framework == "router-config");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/faq" && endpoint.Framework == "router-config");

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

            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/" && endpoint.Framework == "vite");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/about" && endpoint.Framework == "vite");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/contact.html" && endpoint.Framework == "vite");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/docs" && endpoint.Framework == "vite");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/dashboard" && endpoint.Framework == "router-config");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/settings" && endpoint.Framework == "router-config");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/posts/:postId" && endpoint.Framework == "router-config");
            Assert.DoesNotContain(result.Endpoints, endpoint => endpoint.Path == "/not-a-route");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/account" && endpoint.Framework == "remix");
            Assert.Contains(result.Endpoints, endpoint => endpoint.Path == "/help/:topic" && endpoint.Framework == "remix");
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
            Assert.Contains(document.RootElement.GetProperty("resources").EnumerateArray(), resource => resource.GetProperty("path").GetString() == "/robots.txt" && resource.GetProperty("found").GetBoolean());
            Assert.Contains(document.RootElement.GetProperty("findings").EnumerateArray(), finding => finding.GetProperty("code").GetString() == "repository.sitemap.missing");
        }

        [Fact]
        public void Missing_agent_files_are_reported_without_failing_the_audit()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("pages/index.tsx", "export default function Page() { return null; }");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => finding.Code == "repository.robots.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "repository.sitemap.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "repository.llms.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "repository.llms-json.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "repository.feed.missing");
            Assert.True(result.Report.Passed);
        }

        [Fact]
        public void A_top_level_jsonld_array_is_valid()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">[{\"@context\":\"https://schema.org\",\"@type\":\"Organization\",\"name\":\"Example\"},{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\",\"name\":\"Example\"}]</script></body></html>");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "jsonld.block.invalid");
        }

        [Fact]
        public void An_invalid_sitemap_and_jsonld_are_errors()
        {
            using TempRepo repo = new TempRepo();
            repo.Write("public/index.html", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">{not json}</script></body></html>");
            repo.Write("public/sitemap.xml", "not xml");

            RepositoryAuditResult result = RepositoryAudit.Check(repo.Root);

            Assert.Contains(result.Report.Findings, finding => finding.Code == "sitemap.invalid" && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "jsonld.block.invalid" && finding.Severity == SeoSeverity.Error);
            Assert.False(result.Report.Passed);
        }

        [Fact]
        public void A_missing_directory_is_rejected()
        {
            Assert.Throws<DirectoryNotFoundException>(() => RepositoryAudit.Check(Path.Combine(Path.GetTempPath(), "anointed-seo-missing-" + Guid.NewGuid().ToString("N"))));
            Assert.Throws<ArgumentException>(() => RepositoryAudit.Check(" "));
        }

        private static string PageFor(string path)
        {
            return Page.Replace("https://example.com/", "https://example.com" + (path == "/" ? "/" : path), StringComparison.Ordinal);
        }

        private sealed class TempRepo : IDisposable
        {
            internal TempRepo()
            {
                Root = Path.Combine(Path.GetTempPath(), "anointed-seo-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Root);
            }

            internal string Root { get; }

            internal void Write(string relative, string content)
            {
                string path = Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, content);
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(Root, true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
