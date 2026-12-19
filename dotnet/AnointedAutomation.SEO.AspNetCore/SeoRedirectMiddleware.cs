// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>
    /// Options for <see cref="SeoRedirectMiddleware"/>: the redirect table, the site origin used to make targets
    /// absolute, and whether non-canonical paths are redirected.
    /// </summary>
    public sealed class SeoRedirectOptions
    {

        /// <summary>The canonical rules applied when <see cref="EnforceCanonical"/> is true.</summary>
        public CanonicalOptions Canonical { get; set; } = new CanonicalOptions();

        /// <summary>
        /// When true, a GET or HEAD for a non-canonical path (trailing slash, host or path case, tracking parameters)
        /// answers 301 with the canonical path. Default false: only <see cref="Table"/> rules redirect.
        /// </summary>
        public bool EnforceCanonical { get; set; }

        /// <summary>
        /// The site origin, for example <c>https://example.com</c>. When null, the Location header stays relative and
        /// the browser resolves it against the request's own host.
        /// </summary>
        public Uri? Origin { get; set; }
        /// <summary>The permanent redirects. Default empty.</summary>
        public RedirectTable Table { get; set; } = new RedirectTable();
    }

    /// <summary>
    /// Applies a <see cref="RedirectTable"/> to GET and HEAD requests, answering the rule's 301 or 308, and optionally
    /// redirects non-canonical paths. Register it with
    /// <see cref="SeoApplicationBuilderExtensions.UseSeoRedirects"/> before the endpoints that serve pages.
    /// </summary>
    public sealed class SeoRedirectMiddleware
    {
        private readonly RedirectEngine _engine;
        private readonly RequestDelegate _next;
        private readonly SeoRedirectOptions _options;

        /// <summary>Creates the middleware.</summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="options">The table and canonical rules.</param>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> or <paramref name="options"/> is null.</exception>
        public SeoRedirectMiddleware(RequestDelegate next, SeoRedirectOptions options)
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
            _engine = new RedirectEngine(options.Table, options.Origin);
        }

        /// <summary>Handles one request: redirects when a rule or the canonical rules match, otherwise continues.</summary>
        /// <param name="context">The request context.</param>
        /// <returns>A task that completes when the request is handled.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (IsRedirectableRequest(context))
            {
                string path = GetRequestPath(context);
                string query = GetRequestQuery(context);
                if (TryRedirect(context, path + query))
                {
                    return;
                }
            }

            await _next(context).ConfigureAwait(false);
        }

        private static string GetRequestPath(HttpContext context)
        {
            string? path = context.Request.Path.Value;
            if (path == null || path.Length == 0)
            {
                return "/";
            }
            return path;
        }

        private static string GetRequestQuery(HttpContext context)
        {
            string? query = context.Request.QueryString.Value;
            if (query == null)
            {
                return string.Empty;
            }
            return query;
        }

        private static bool IsRedirectableRequest(HttpContext context)
        {
            return (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                && !context.Response.HasStarted;
        }

        private static bool IsSafeLocation(string location)
        {
            return !location.StartsWith("//", StringComparison.Ordinal)
                && !location.StartsWith("/\\", StringComparison.Ordinal)
                && !location.StartsWith("\\\\", StringComparison.Ordinal)
                && !location.StartsWith("\\", StringComparison.Ordinal);
        }

        private bool TryRedirect(HttpContext context, string pathAndQuery)
        {
            RedirectResult result = _engine.Evaluate(pathAndQuery);
            if (result.applies && !result.loop && result.Location != null && IsSafeLocation(result.Location))
            {
                context.Response.StatusCode = result.statusCode;
                context.Response.Headers.Location = result.Location;
                return true;
            }

            if (_options.EnforceCanonical)
            {
                string canonical = CanonicalUrl.NormalizePath(pathAndQuery, _options.Canonical);
                if (IsSafeLocation(canonical) && !string.Equals(canonical, pathAndQuery, StringComparison.Ordinal))
                {
                    context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                    context.Response.Headers.Location = canonical;
                    return true;
                }
            }
            return false;
        }
    }
}
