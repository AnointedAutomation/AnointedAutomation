// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.SEO.Markdown
{
    /// <summary>
    /// A request to <see cref="MarkdownNegotiation.Handle"/>. The provider is an abstraction over the site, so the same
    /// handler serves ASP.NET Core, Express and Next.js without this package depending on any of them.
    /// </summary>
    public sealed class MarkdownRequest
    {
        /// <summary>Creates a request.</summary>
        /// <param name="method">HTTP method, for example GET or HEAD.</param>
        /// <param name="path">Request path, for example <c>/pricing</c> or <c>/pricing.md</c>.</param>
        /// <param name="acceptHeader">The Accept header value, or null when the client sent none.</param>
        /// <param name="htmlProvider">Returns the page HTML for a path, or null when the page does not exist.</param>
        /// <exception cref="ArgumentException"><paramref name="method"/> or <paramref name="path"/> is null or blank.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="htmlProvider"/> is null.</exception>
        public MarkdownRequest(string method, string path, string? acceptHeader, Func<string, string?> htmlProvider)
        {
            if (string.IsNullOrWhiteSpace(method))
            {
                throw new ArgumentException("A request needs a method.", nameof(method));
            }
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A request needs a path.", nameof(path));
            }
            Method = method;
            Path = path;
            AcceptHeader = acceptHeader;
            if (htmlProvider == null)
            {
                throw new ArgumentNullException(nameof(htmlProvider));
            }
            HtmlProvider = htmlProvider;
        }

        /// <summary>The Accept header value, or null when the client sent none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? AcceptHeader { get; }

        /// <summary>Returns the page HTML for a path, or null when the page does not exist.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public Func<string, string?> HtmlProvider { get; }

        /// <summary>HTTP method, for example GET or HEAD.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Method { get; }

        /// <summary>Request path, for example <c>/pricing</c> or <c>/pricing.md</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Path { get; }
    }
}
