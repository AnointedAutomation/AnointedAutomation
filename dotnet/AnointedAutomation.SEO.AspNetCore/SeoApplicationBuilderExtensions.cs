// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.AspNetCore.Builder;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>Registers the Anointed SEO middleware on an ASP.NET Core pipeline.</summary>
    public static class SeoApplicationBuilderExtensions
    {
        /// <summary>
        /// Adds permanent redirects and canonical URL enforcement. Register it early, before the endpoints that serve
        /// pages, so a redirect answer never runs the page pipeline.
        /// </summary>
        /// <param name="app">The application pipeline.</param>
        /// <param name="configure">Configures the redirect table and canonical rules.</param>
        /// <returns>The same pipeline, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="app"/> is null.</exception>
        public static IApplicationBuilder UseSeoRedirects(this IApplicationBuilder app, Action<SeoRedirectOptions>? configure = null)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }
            SeoRedirectOptions options = new SeoRedirectOptions();
            if (configure != null)
            {
                configure(options);
            }
            return app.UseMiddleware<SeoRedirectMiddleware>(options);
        }

        /// <summary>
        /// Serves the IndexNow key file at <c>/{key}.txt</c>, so an engine can verify a submission's key. Register it
        /// before the endpoints that serve pages.
        /// </summary>
        /// <param name="app">The application pipeline.</param>
        /// <param name="key">The IndexNow key (8 to 128 letters, digits or dashes).</param>
        /// <returns>The same pipeline, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="app"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="key"/> is not a valid key.</exception>
        public static IApplicationBuilder UseIndexNowKey(this IApplicationBuilder app, string key)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }
            return app.UseMiddleware<IndexNowKeyMiddleware>(key);
        }

        /// <summary>
        /// Adds Markdown content negotiation: <c>Accept: text/markdown</c> and <c>.md</c> URLs get a clean Markdown
        /// version of the page, with <c>Vary: Accept</c>. Register it before the endpoints that render pages.
        /// </summary>
        /// <param name="app">The application pipeline.</param>
        /// <param name="configure">Configures the negotiation options.</param>
        /// <returns>The same pipeline, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="app"/> is null.</exception>
        public static IApplicationBuilder UseMarkdownNegotiation(this IApplicationBuilder app, Action<MarkdownNegotiationOptions>? configure = null)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }
            MarkdownNegotiationOptions options = new MarkdownNegotiationOptions();
            if (configure != null)
            {
                configure(options);
            }
            return app.UseMiddleware<MarkdownNegotiationMiddleware>(options);
        }
    }
}
