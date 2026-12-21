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

    /// <summary>
    /// The outcome of <see cref="MarkdownNegotiation.Handle"/>. When <see cref="handled"/> is false the caller keeps its
    /// normal HTML pipeline; when it is true the caller sends <see cref="Body"/> with <see cref="ContentType"/>.
    /// </summary>
    public sealed class MarkdownResponse
    {
        /// <summary>Creates a response.</summary>
        /// <param name="statusCode">HTTP status code.</param>
        /// <param name="body">Response body.</param>
        /// <param name="contentType">Content-Type header value.</param>
        /// <param name="handled">True when this response replaces the HTML pipeline.</param>
        public MarkdownResponse(int statusCode, string body, string contentType, bool handled)
        {
            this.statusCode = statusCode;
            Body = body;
            ContentType = contentType;
            this.handled = handled;
        }

        /// <summary>Response body.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Body { get; }

        /// <summary>Content-Type header value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string ContentType { get; }

        /// <summary>True when this response replaces the HTML pipeline (the caller must not call next).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool handled { get; }

        /// <summary>HTTP status code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int statusCode { get; }

        /// <summary>Vary header value; content negotiated on Accept, so it is always the header name.</summary>
        public static string Vary
        {
            get { return "Accept"; }
        }
    }

    /// <summary>
    /// Serves a clean Markdown version of a page when the request asks for it: <c>Accept: text/markdown</c> preferred
    /// over text/html by q-value, or the optional <c>.md</c> URL. Every response tells caches to vary on Accept.
    /// </summary>
    public static class MarkdownNegotiation
    {

        /// <summary>The HTML content type.</summary>
        public const string HtmlContentType = "text/html; charset=utf-8";
        /// <summary>The Markdown content type.</summary>
        public const string MarkdownContentType = "text/markdown; charset=utf-8";

        /// <summary>
        /// True when the Accept header prefers Markdown over HTML. A bare <c>*/*</c> does not: any client that sends it
        /// gets HTML, so only an explicit preference switches the representation.
        /// </summary>
        /// <param name="acceptHeader">The Accept header value.</param>
        /// <returns>True when text/markdown has the highest q-value and that q-value is above zero.</returns>
        public static bool AcceptsMarkdown(string? acceptHeader)
        {
            if (string.IsNullOrWhiteSpace(acceptHeader))
            {
                return false;
            }

            double markdown = 0;
            double html = 0;
            string[] ranges = acceptHeader.Split(',');
            for (int i = 0; i < ranges.Length; i++)
            {
                ApplyRange(ranges[i], ref markdown, ref html);
            }

            return markdown > 0 && markdown > html;
        }

        /// <summary>Handles one request, returning either the Markdown response or a pass-through result.</summary>
        /// <param name="request">The request. Must not be null.</param>
        /// <returns>The response to send, or <see cref="MarkdownResponse.handled"/> false to continue with HTML.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
        public static MarkdownResponse Handle(MarkdownRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (!string.Equals(request.Method, "GET", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(request.Method, "HEAD", StringComparison.OrdinalIgnoreCase))
            {
                return new MarkdownResponse(405, "Method Not Allowed", "text/plain; charset=utf-8", true);
            }

            string target = TargetPath(request.Path, out bool markdownPath);

            if (!markdownPath && !AcceptsMarkdown(request.AcceptHeader))
            {
                return new MarkdownResponse(200, string.Empty, HtmlContentType, false);
            }

            string? html = request.HtmlProvider(target);
            if (html == null)
            {
                return new MarkdownResponse(404, "Not Found", "text/plain; charset=utf-8", true);
            }

            return new MarkdownResponse(200, HtmlMarkdownConverter.ToMarkdown(html), MarkdownContentType, true);
        }

        /// <summary>Strips a query string and fragment and normalizes a trailing slash, keeping the .md suffix.</summary>
        /// <param name="path">The raw request path.</param>
        /// <returns>A path that starts with a slash.</returns>
        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "/";
            }
            string value = path.Trim();
            int query = value.IndexOf('?');
            if (query >= 0)
            {
                value = value.Substring(0, query);
            }
            int fragment = value.IndexOf('#');
            if (fragment >= 0)
            {
                value = value.Substring(0, fragment);
            }
            if (value.Length == 0)
            {
                return "/";
            }
            if (value[0] != '/')
            {
                value = "/" + value;
            }
            return value;
        }

        private static void ApplyRange(string range, ref double markdown, ref double html)
        {
            string trimmed = range.Trim();
            if (trimmed.Length == 0)
            {
                return;
            }
            string media = MediaName(trimmed, out string parameters);
            double quality = ParseQuality(parameters);
            if (IsMarkdownMedia(media))
            {
                markdown = Math.Max(markdown, quality);
            }
            else if (string.Equals(media, "text/html", StringComparison.Ordinal))
            {
                html = Math.Max(html, quality);
            }
            else if (IsAnyMedia(media))
            {
                markdown = Math.Max(markdown, quality);
                html = Math.Max(html, quality);
            }
        }

        private static bool IsAnyMedia(string media)
        {
            return string.Equals(media, "text/*", StringComparison.Ordinal)
                || string.Equals(media, "*/*", StringComparison.Ordinal);
        }

        private static bool IsMarkdownMedia(string media)
        {
            return string.Equals(media, "text/markdown", StringComparison.Ordinal)
                || string.Equals(media, "text/x-markdown", StringComparison.Ordinal);
        }

        private static string MediaName(string trimmed, out string parameters)
        {
            int semicolon = trimmed.IndexOf(';');
            parameters = semicolon < 0 ? string.Empty : trimmed.Substring(semicolon + 1);
            string media = semicolon < 0 ? trimmed : trimmed.Substring(0, semicolon);
            return media.Trim().ToLowerInvariant();
        }

        private static double ParseQuality(string parametersText)
        {
            double quality = 1;
            string[] parameters = parametersText.Split(';');
            for (int p = 0; p < parameters.Length; p++)
            {
                string parameter = parameters[p].Trim();
                if (parameter.StartsWith("q=", StringComparison.OrdinalIgnoreCase)
                    && double.TryParse(parameter.Substring(2), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                {
                    quality = parsed;
                }
            }
            return quality;
        }

        private static string TargetPath(string path, out bool markdownPath)
        {
            string normalized = NormalizePath(path);
            markdownPath = normalized.Length > 3 && normalized.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
            string target = markdownPath ? normalized.Substring(0, normalized.Length - 3) : normalized;
            if (target.Length == 0 || target[0] != '/')
            {
                target = "/" + target;
            }
            return target;
        }
    }
}
