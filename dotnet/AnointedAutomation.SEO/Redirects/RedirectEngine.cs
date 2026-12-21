// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.SEO.Redirects
{
    /// <summary>
    /// The host-facing entry point: applies a <see cref="RedirectTable"/> to a requested path and resolves relative
    /// targets against the site's origin. ASP.NET Core and Express hosts map <see cref="Evaluate"/> to a 301/308
    /// response themselves, so this package needs no web framework reference.
    /// </summary>
    public sealed class RedirectEngine
    {
        private readonly Uri? _origin;
        private readonly RedirectTable _table;

        /// <summary>Creates an engine.</summary>
        /// <param name="table">The redirect table.</param>
        /// <param name="origin">The site origin used to make relative targets absolute, for example <c>https://example.com</c>. Null keeps targets relative.</param>
        /// <exception cref="ArgumentNullException"><paramref name="table"/> is null.</exception>
        public RedirectEngine(RedirectTable table, Uri? origin = null)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }
            _table = table;
            _origin = origin;
        }

        /// <summary>The table the engine applies.</summary>
        public RedirectTable Table { get { return _table; } }

        /// <summary>
        /// Applies the table and, when an origin was supplied, makes the target absolute.
        /// </summary>
        /// <param name="pathAndQuery">The requested path, with an optional query string.</param>
        /// <returns>The redirect result, with an absolute <see cref="RedirectResult.Location"/> when an origin is known.</returns>
        /// <exception cref="ArgumentException"><paramref name="pathAndQuery"/> is null or whitespace.</exception>
        public RedirectResult Evaluate(string pathAndQuery)
        {
            RedirectResult result = _table.Apply(pathAndQuery);
            if (!result.applies || result.Location == null || _origin == null)
            {
                return result;
            }
            if (IsAbsoluteHttpLocation(result.Location))
            {
                return result;
            }
            string location = NormalizeLocation(result.Location);
            return new RedirectResult(true, new Uri(_origin, location).AbsoluteUri, result.statusCode, result.Chain, result.loop);
        }

        /// <summary>
        /// True when the request path is not the canonical spelling of itself and should be redirected to
        /// <paramref name="canonicalPath"/> for search consistency (a trailing slash, host case or tracking parameter
        /// difference).
        /// </summary>
        /// <param name="pathAndQuery">The requested path, with an optional query string.</param>
        /// <param name="canonicalPath">The canonical spelling, when the method returns true.</param>
        /// <param name="options">The canonical rules; null uses the defaults.</param>
        /// <returns>True when the path differs from its canonical spelling.</returns>
        public static bool IsNonCanonical(string pathAndQuery, out string canonicalPath, CanonicalOptions? options = null)
        {
            canonicalPath = CanonicalUrl.NormalizePath(pathAndQuery, options);
            return !string.Equals(pathAndQuery, canonicalPath, StringComparison.Ordinal);
        }

        private static bool IsAbsoluteHttpLocation(string location)
        {
            return Uri.TryCreate(location, UriKind.Absolute, out Uri? absolute)
                && (string.Equals(absolute.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    || string.Equals(absolute.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static bool IsSlash(char value)
        {
            return value == '/' || value == '\\';
        }

        private static string NormalizeLocation(string location)
        {
            if (location.Length >= 2 && IsSlash(location[0]) && IsSlash(location[1]))
            {
                return "/" + location.TrimStart('/', '\\');
            }
            if (location.Length == 0 || !IsSlash(location[0]))
            {
                return "/" + location;
            }
            if (location[0] == '\\')
            {
                return "/" + location.TrimStart('\\');
            }
            return location;
        }
    }
}
