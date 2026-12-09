// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.SEO.AspNetCore.Tests
{
    public sealed class SeoRedirectMiddlewareTests
    {
        private static DefaultHttpContext Context(string path, string method = "GET", string? query = null)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = method;
            context.Request.Path = path;
            context.Request.QueryString = new QueryString(query);
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static RequestDelegate Terminal(Action<HttpContext>? onCall = null)
        {
            return context =>
            {
                onCall?.Invoke(context);
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            };
        }

        [Fact]
        public async Task A_table_rule_answers_301_with_the_target()
        {
            bool called = false;
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(_ => called = true),
                new SeoRedirectOptions { Table = new RedirectTable().Add("/old", "/new") });

            DefaultHttpContext context = Context("/old");
            await middleware.InvokeAsync(context);

            Assert.False(called);
            Assert.Equal(301, context.Response.StatusCode);
            Assert.Equal("/new", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task A_308_rule_keeps_its_status_and_a_wildcard_carries_the_rest_of_the_path()
        {
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(),
                new SeoRedirectOptions { Table = new RedirectTable().Add("/docs/*", "/documentation/*", 308) });

            DefaultHttpContext context = Context("/docs/getting-started");
            await middleware.InvokeAsync(context);

            Assert.Equal(308, context.Response.StatusCode);
            Assert.Equal("/documentation/getting-started", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task The_origin_makes_the_location_absolute()
        {
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(),
                new SeoRedirectOptions
                {
                    Table = new RedirectTable().Add("/old", "/new"),
                    Origin = new Uri("https://example.com")
                });

            DefaultHttpContext context = Context("/old");
            await middleware.InvokeAsync(context);

            Assert.Equal("https://example.com/new", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task A_loop_falls_through_to_the_next_middleware()
        {
            bool called = false;
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(_ => called = true),
                new SeoRedirectOptions { Table = new RedirectTable().Add("/a", "/b").Add("/b", "/a") });

            DefaultHttpContext context = Context("/a");
            await middleware.InvokeAsync(context);

            Assert.True(called);
            Assert.Equal(200, context.Response.StatusCode);
        }

        [Fact]
        public async Task A_post_is_never_redirected()
        {
            bool called = false;
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(_ => called = true),
                new SeoRedirectOptions { Table = new RedirectTable().Add("/old", "/new") });

            DefaultHttpContext context = Context("/old", "POST");
            await middleware.InvokeAsync(context);

            Assert.True(called);
            Assert.Equal(200, context.Response.StatusCode);
        }

        [Fact]
        public async Task Canonical_enforcement_redirects_a_non_canonical_path_once()
        {
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(),
                new SeoRedirectOptions
                {
                    EnforceCanonical = true,
                    Canonical = new CanonicalOptions
                    {
                        lowercasePath = true,
                        trailingSlash = TrailingSlashMode.Remove
                    }
                });

            DefaultHttpContext context = Context("/Products/");
            await middleware.InvokeAsync(context);

            Assert.Equal(301, context.Response.StatusCode);
            Assert.Equal("/products", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task Canonical_enforcement_never_emits_a_scheme_relative_location()
        {
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(),
                new SeoRedirectOptions { EnforceCanonical = true });

            DefaultHttpContext context = Context("//evil.com/");
            await middleware.InvokeAsync(context);

            Assert.Equal(301, context.Response.StatusCode);
            Assert.Equal("/evil.com", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task Canonical_enforcement_drops_tracking_parameters()
        {
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(),
                new SeoRedirectOptions { EnforceCanonical = true });

            DefaultHttpContext context = Context("/pricing", query: "?utm_source=newsletter&page=2");
            await middleware.InvokeAsync(context);

            Assert.Equal(301, context.Response.StatusCode);
            Assert.Equal("/pricing?page=2", context.Response.Headers.Location.ToString());
        }

        [Fact]
        public async Task A_canonical_path_continues_to_the_next_middleware()
        {
            bool called = false;
            SeoRedirectMiddleware middleware = new SeoRedirectMiddleware(
                Terminal(_ => called = true),
                new SeoRedirectOptions { EnforceCanonical = true });

            DefaultHttpContext context = Context("/pricing");
            await middleware.InvokeAsync(context);

            Assert.True(called);
            Assert.Equal(200, context.Response.StatusCode);
        }

        [Fact]
        public async Task UseSeoRedirects_registers_the_middleware()
        {
            ApplicationBuilder builder = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            builder.UseSeoRedirects(options => options.Table.Add("/old", "/new"));
            builder.Run(Terminal());
            RequestDelegate pipeline = builder.Build();

            DefaultHttpContext context = Context("/old");
            await pipeline(context);

            Assert.Equal(301, context.Response.StatusCode);
            Assert.Equal("/new", context.Response.Headers.Location.ToString());
        }
    }
}
