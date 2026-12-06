// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.SEO.AspNetCore.Tests
{
    public sealed class MarkdownNegotiationMiddlewareTests
    {
        private const string Page =
            "<html><head><title>Pricing</title></head><body>"
            + "<nav>Menu</nav><h1>Pricing</h1><p>Simple pricing.</p>"
            + "<script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"Product\"}</script>"
            + "</body></html>";

        private static async Task<(DefaultHttpContext Context, string Body)> RunAsync(
            string path,
            string accept,
            string method = "GET",
            string contentType = "text/html; charset=utf-8",
            string body = Page)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = method;
            context.Request.Path = path;
            context.Request.Headers.Accept = accept;
            MemoryStream responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            MarkdownNegotiationMiddleware middleware = new MarkdownNegotiationMiddleware(
                async current =>
                {
                    current.Response.StatusCode = StatusCodes.Status200OK;
                    current.Response.ContentType = contentType;
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    await current.Response.Body.WriteAsync(bytes, 0, bytes.Length);
                },
                new MarkdownNegotiationOptions());

            await middleware.InvokeAsync(context);
            responseBody.Position = 0;
            using StreamReader reader = new StreamReader(responseBody, Encoding.UTF8);
            return (context, await reader.ReadToEndAsync());
        }

        [Fact]
        public async Task An_accept_header_that_prefers_markdown_gets_markdown_with_vary_accept()
        {
            (DefaultHttpContext context, string body) = await RunAsync("/pricing", "text/markdown");

            Assert.StartsWith("text/markdown", context.Response.ContentType);
            Assert.Contains("# Pricing", body);
            Assert.Contains("Simple pricing.", body);
            Assert.DoesNotContain("Menu", body);
            Assert.Contains("Structured data", body);
            Assert.Contains("Accept", context.Response.Headers.Vary.ToString());
            Assert.Equal(Encoding.UTF8.GetByteCount(body), context.Response.ContentLength);
        }

        [Fact]
        public async Task An_html_client_keeps_the_html_and_still_gets_vary_accept()
        {
            (DefaultHttpContext context, string body) = await RunAsync("/pricing", "text/html");

            Assert.StartsWith("text/html", context.Response.ContentType);
            Assert.Equal(Page, body);
            Assert.Contains("Accept", context.Response.Headers.Vary.ToString());
        }

        [Fact]
        public async Task A_markdown_path_is_rewritten_to_the_page_and_served_as_markdown()
        {
            string? seenPath = null;
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/pricing.md";
            context.Request.Headers.Accept = "text/html";
            MemoryStream responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            MarkdownNegotiationMiddleware middleware = new MarkdownNegotiationMiddleware(
                async current =>
                {
                    seenPath = current.Request.Path.Value;
                    current.Response.StatusCode = StatusCodes.Status200OK;
                    current.Response.ContentType = "text/html";
                    byte[] bytes = Encoding.UTF8.GetBytes(Page);
                    await current.Response.Body.WriteAsync(bytes, 0, bytes.Length);
                },
                new MarkdownNegotiationOptions());

            await middleware.InvokeAsync(context);

            Assert.Equal("/pricing", seenPath);
            Assert.Equal("/pricing.md", context.Request.Path.Value);
            Assert.StartsWith("text/markdown", context.Response.ContentType);
            responseBody.Position = 0;
            using StreamReader reader = new StreamReader(responseBody, Encoding.UTF8);
            Assert.Contains("# Pricing", await reader.ReadToEndAsync());
        }

        [Fact]
        public async Task A_non_html_response_passes_through_unchanged()
        {
            (DefaultHttpContext context, string body) = await RunAsync(
                "/api/pricing",
                "text/markdown",
                contentType: "application/json",
                body: "{\"price\":10}");

            Assert.StartsWith("application/json", context.Response.ContentType);
            Assert.Equal("{\"price\":10}", body);
        }

        [Fact]
        public async Task A_post_passes_through_unchanged()
        {
            (DefaultHttpContext context, string body) = await RunAsync("/pricing", "text/markdown", method: "POST");

            Assert.StartsWith("text/html", context.Response.ContentType);
            Assert.Equal(Page, body);
        }

        [Fact]
        public async Task Existing_vary_values_are_kept_and_accept_is_added_once()
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/pricing";
            context.Request.Headers.Accept = "text/html";
            context.Response.Body = new MemoryStream();
            MarkdownNegotiationMiddleware middleware = new MarkdownNegotiationMiddleware(
                async current =>
                {
                    current.Response.StatusCode = StatusCodes.Status200OK;
                    current.Response.ContentType = "text/html";
                    current.Response.Headers.Vary = "Accept-Encoding";
                    byte[] bytes = Encoding.UTF8.GetBytes(Page);
                    await current.Response.Body.WriteAsync(bytes, 0, bytes.Length);
                },
                new MarkdownNegotiationOptions());

            await middleware.InvokeAsync(context);

            string vary = context.Response.Headers.Vary.ToString();
            Assert.Contains("Accept-Encoding", vary);
            Assert.Contains("Accept", vary);
        }

        [Fact]
        public async Task UseMarkdownNegotiation_registers_the_middleware()
        {
            ApplicationBuilder builder = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            builder.UseMarkdownNegotiation();
            builder.Run(async current =>
            {
                current.Response.StatusCode = StatusCodes.Status200OK;
                current.Response.ContentType = "text/html";
                byte[] bytes = Encoding.UTF8.GetBytes(Page);
                await current.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            });
            RequestDelegate pipeline = builder.Build();

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/pricing";
            context.Request.Headers.Accept = "text/markdown";
            context.Response.Body = new MemoryStream();

            await pipeline(context);

            Assert.StartsWith("text/markdown", context.Response.ContentType);
        }
    }
}
