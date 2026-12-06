// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Markdown;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>Options for <see cref="MarkdownNegotiationMiddleware"/>.</summary>
    public sealed class MarkdownNegotiationOptions
    {
        /// <summary>
        /// When true (the default), a request for <c>/pricing.md</c> is rewritten to <c>/pricing</c> and answered with
        /// that page's Markdown, so agents can ask for a Markdown URL as well as through the Accept header.
        /// </summary>
        public bool AllowMarkdownPath { get; set; } = true;
    }

    /// <summary>
    /// Serves a clean Markdown version of an HTML page when the request asks for it: <c>Accept: text/markdown</c>
    /// preferred over text/html by q-value, or the optional <c>.md</c> URL. The downstream HTML response is buffered,
    /// converted with <see cref="HtmlMarkdownConverter"/> and sent as <c>text/markdown; charset=utf-8</c>; every HTML
    /// and Markdown answer carries <c>Vary: Accept</c> so caches keep the two representations apart. Non-HTML responses
    /// pass through untouched. Register it with
    /// <see cref="SeoApplicationBuilderExtensions.UseMarkdownNegotiation"/>.
    /// </summary>
    public sealed class MarkdownNegotiationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly MarkdownNegotiationOptions _options;

        /// <summary>Creates the middleware.</summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="options">The negotiation options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> or <paramref name="options"/> is null.</exception>
        public MarkdownNegotiationMiddleware(RequestDelegate next, MarkdownNegotiationOptions options)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            _next = next;
            _options = options;
        }

        /// <summary>Handles one request.</summary>
        /// <param name="context">The request context.</param>
        /// <returns>A task that completes when the request is handled.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            string? path = context.Request.Path.Value;
            if (path == null)
            {
                path = "/";
            }
            if (path.Length == 0)
            {
                path = "/";
            }
            bool markdownPath = _options.AllowMarkdownPath
                && path.Length > 3
                && path.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
            bool acceptsMarkdown = markdownPath
                || MarkdownNegotiation.AcceptsMarkdown(context.Request.Headers.Accept.ToString());

            if (!acceptsMarkdown)
            {
                await _next(context).ConfigureAwait(false);
                if (!context.Response.HasStarted && IsHtml(context.Response.ContentType))
                {
                    AppendVaryAccept(context.Response);
                }
                return;
            }

            PathString originalPath = context.Request.Path;
            if (markdownPath)
            {
                context.Request.Path = new PathString(path.Substring(0, path.Length - 3));
            }

            Stream originalBody = context.Response.Body;
            using (MemoryStream buffer = new MemoryStream())
            {
                context.Response.Body = buffer;
                try
                {
                    await _next(context).ConfigureAwait(false);
                }
                finally
                {
                    if (!context.Response.HasStarted)
                    {
                        context.Response.Body = originalBody;
                    }
                    if (markdownPath)
                    {
                        context.Request.Path = originalPath;
                    }
                }

                buffer.Position = 0;
                if (context.Response.HasStarted)
                {
                    await buffer.CopyToAsync(originalBody).ConfigureAwait(false);
                    return;
                }

                if (context.Response.StatusCode != StatusCodes.Status200OK || !IsHtml(context.Response.ContentType))
                {
                    await buffer.CopyToAsync(originalBody).ConfigureAwait(false);
                    return;
                }

                string html;
                using (StreamReader reader = new StreamReader(buffer, Encoding.UTF8, true, 1024, leaveOpen: true))
                {
                    html = await reader.ReadToEndAsync().ConfigureAwait(false);
                }

                byte[] markdown = Encoding.UTF8.GetBytes(HtmlMarkdownConverter.ToMarkdown(html));
                context.Response.ContentType = MarkdownNegotiation.MarkdownContentType;
                context.Response.ContentLength = markdown.Length;
                AppendVaryAccept(context.Response);
                if (HttpMethods.IsGet(context.Request.Method))
                {
                    await originalBody.WriteAsync(markdown, 0, markdown.Length).ConfigureAwait(false);
                }
            }
        }

        private static bool IsHtml(string? contentType)
        {
            return contentType != null && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private static void AppendVaryAccept(HttpResponse response)
        {
            string existing = response.Headers.Vary.ToString();
            if (existing.Length == 0)
            {
                response.Headers.Vary = "Accept";
                return;
            }
            string[] values = existing.Split(',');
            for (int i = 0; i < values.Length; i++)
            {
                string value = values[i].Trim();
                if (value.Equals("Accept", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "*", StringComparison.Ordinal))
                {
                    return;
                }
            }
            response.Headers.Append("Vary", "Accept");
        }
    }
}
