// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.SEO.IndexNow;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>
    /// Serves the IndexNow key file at <c>/{key}.txt</c>, the address every engine fetches to verify a submission's key.
    /// Register it with <see cref="SeoApplicationBuilderExtensions.UseIndexNowKey"/> before the endpoints that serve
    /// pages, so the key file never renders a page.
    /// </summary>
    public sealed class IndexNowKeyMiddleware
    {
        private const char UrlPathSeparator = '/';
        private readonly byte[] _body;
        private readonly RequestDelegate _next;
        private readonly string _path;

        /// <summary>Creates the middleware.</summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="key">The IndexNow key (8 to 128 letters, digits or dashes).</param>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid key.</exception>
        public IndexNowKeyMiddleware(RequestDelegate next, string key)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }
            _next = next;
            if (!IndexNowClient.IsValidKey(key))
            {
                throw new ArgumentException("An IndexNow key is 8 to 128 letters, digits or dashes.", nameof(key));
            }
            _path = UrlPathSeparator + key + ".txt";
            _body = System.Text.Encoding.UTF8.GetBytes(IndexNowKey.FileContent(key));
        }

        /// <summary>The path the key file is served at.</summary>
        public string Path { get { return _path; } }

        /// <summary>Serves the key file for a GET or HEAD on its path, otherwise continues the pipeline.</summary>
        /// <param name="context">The request context.</param>
        /// <returns>A task that completes when the request is handled.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            string? path = context.Request.Path.Value;
            if (path == null)
            {
                path = string.Empty;
            }
            if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                && string.Equals(path, _path, StringComparison.Ordinal)
                && !context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/plain; charset=utf-8";
                context.Response.Headers.CacheControl = "public, max-age=3600";
                context.Response.ContentLength = _body.Length;
                if (HttpMethods.IsGet(context.Request.Method))
                {
                    await context.Response.Body.WriteAsync(_body, 0, _body.Length, context.RequestAborted).ConfigureAwait(false);
                }
                return;
            }

            await _next(context).ConfigureAwait(false);
        }
    }
}
