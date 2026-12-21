// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.SEO.Redirects
{
    /// <summary>What to do with a trailing slash on a path.</summary>
    public enum TrailingSlashMode
    {
        /// <summary>Leave the path as it is.</summary>
        None = 0,

        /// <summary>Keep the slash that is there, add nothing.</summary>
        Keep = 1,

        /// <summary>Append a slash when the path has none.</summary>
        Add = 2,

        /// <summary>Remove a trailing slash (except on the root path).</summary>
        Remove = 3
    }

    /// <summary>
    /// Rules for the one canonical spelling of a URL: host case, path case, trailing slash, tracking parameters and
    /// query ordering. Every default is safe for search: lowercase host, no tracking parameters, fragment removed.
    /// </summary>
    public sealed class CanonicalOptions
    {

        /// <summary>
        /// Parameters to keep even when <see cref="removeTrackingParameters"/> is true, for example <c>utm_source</c>
        /// when it is meaningful on a landing page.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ISet<string>? keepQueryParameters { get; set; }

        /// <summary>Lowercase the host. Default true; hosts are case-insensitive.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool lowercaseHost { get; set; } = true;

        /// <summary>Lowercase the path. Default false; paths can be case-sensitive on the server.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool lowercasePath { get; set; }

        /// <summary>Remove tracking parameters (see <see cref="CanonicalUrl.IsTrackingParameter"/>). Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool removeTrackingParameters { get; set; } = true;

        /// <summary>Sort the remaining query parameters by name, then value. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool sortQueryParameters { get; set; } = true;

        /// <summary>Remove the fragment. Default true; fragments are never sent to the server.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool stripFragment { get; set; } = true;
        /// <summary>What to do with a trailing slash. Default <see cref="TrailingSlashMode.Remove"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TrailingSlashMode trailingSlash { get; set; } = TrailingSlashMode.Remove;
    }

    /// <summary>
    /// Produces the canonical spelling of an absolute URL or a path. Used by the redirect table for matching, by the
    /// meta checker for canonical and hreflang comparison, and by hosts that want to redirect non-canonical addresses.
    /// </summary>
    public static class CanonicalUrl
    {
        private static readonly HashSet<string> TrackingParameters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "gclid",
            "dclid",
            "fbclid",
            "msclkid",
            "yclid",
            "mc_cid",
            "mc_eid",
            "igshid",
            "twclid",
            "ttclid",
            "li_fat_id",
            "vero_id",
            "oly_enc_id",
            "oly_anon_id",
            "_hsenc",
            "_hsmi"
        };

        /// <summary>
        /// True for a known tracking parameter: <c>utm_*</c> and the click ids ad networks append.
        /// </summary>
        /// <param name="name">The query parameter name, without the value.</param>
        /// <returns>True when the parameter only tracks the visit.</returns>
        public static bool IsTrackingParameter(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            if (name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return TrackingParameters.Contains(name);
        }

        /// <summary>
        /// Returns the canonical spelling of an absolute URL, or of a path when the input is not absolute.
        /// </summary>
        /// <param name="url">The URL or path. Not null or empty.</param>
        /// <param name="options">The rules; null uses the defaults.</param>
        /// <returns>The canonical spelling.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is null, empty or whitespace.</exception>
        public static string Normalize(string url, CanonicalOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A URL is required.", nameof(url));
            }
            CanonicalOptions rules = options == null ? new CanonicalOptions() : options;

            string working = url.Trim();
            if (rules.stripFragment)
            {
                int hash = working.IndexOf('#');
                if (hash >= 0)
                {
                    working = working.Substring(0, hash);
                }
            }

            Uri? uri = AsHttpUri(working);
            if (uri == null)
            {
                return NormalizePath(working, rules);
            }

            string path = NormalizePath(uri.AbsolutePath, rules);
            string? query = NormalizeQuery(uri.Query, rules);
            string host = rules.lowercaseHost ? uri.Host.ToLowerInvariant() : uri.Host;
            string authority = uri.IsDefaultPort ? host : host + ":" + uri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string result = uri.Scheme.ToLowerInvariant() + "://" + authority + path;
            if (query != null)
            {
                result += "?" + query;
            }
            return result;
        }

        /// <summary>
        /// Returns the canonical spelling of a path (and optional query) without a scheme or host.
        /// </summary>
        /// <param name="path">The path, for example <c>/products/Shoe/?utm_source=x</c>.</param>
        /// <param name="options">The rules; null uses the defaults.</param>
        /// <returns>The canonical path and query.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null or whitespace.</exception>
        public static string NormalizePath(string path, CanonicalOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }
            CanonicalOptions rules = options == null ? new CanonicalOptions() : options;

            string working = StripFragment(path.Trim(), rules.stripFragment);
            int question = working.IndexOf('?');
            string? query = null;
            if (question >= 0)
            {
                query = working.Substring(question + 1);
                working = working.Substring(0, question);
            }
            working = CollapseLeadingSlashes(working);
            if (rules.lowercasePath)
            {
                working = working.ToLowerInvariant();
            }
            working = NormalizeTrailingSlash(working, rules.trailingSlash);
            string? normalizedQuery = NormalizeQuery(query, rules);
            return normalizedQuery == null ? working : working + "?" + normalizedQuery;
        }

        private static void AddKeptParameter(List<string> kept, string pair, CanonicalOptions rules)
        {
            if (pair.Length == 0)
            {
                return;
            }
            int equals = pair.IndexOf('=');
            string name = equals < 0 ? pair : pair.Substring(0, equals);
            if (rules.removeTrackingParameters && IsTrackingParameter(name) && !IsKept(name, rules))
            {
                return;
            }
            kept.Add(pair);
        }

        private static Uri? AsHttpUri(string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
            {
                return null;
            }
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                return null;
            }
            return uri;
        }

        private static string CollapseLeadingSlashes(string working)
        {
            int firstPathCharacter = 0;
            while (firstPathCharacter < working.Length && (working[firstPathCharacter] == '/' || working[firstPathCharacter] == '\\'))
            {
                firstPathCharacter++;
            }
            return "/" + working.Substring(firstPathCharacter);
        }

        private static bool IsKept(string name, CanonicalOptions rules)
        {
            ISet<string>? keep = rules.keepQueryParameters;
            if (keep == null)
            {
                return false;
            }
            return keep.Any(kept => string.Equals(kept, name, StringComparison.OrdinalIgnoreCase));
        }

        private static string? NormalizeQuery(string? query, CanonicalOptions rules)
        {
            if (string.IsNullOrEmpty(query))
            {
                return null;
            }
            string trimmed = query[0] == '?' ? query.Substring(1) : query;
            if (trimmed.Length == 0)
            {
                return null;
            }

            List<string> kept = new List<string>();
            string[] pairs = trimmed.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                AddKeptParameter(kept, pairs[i], rules);
            }

            if (kept.Count == 0)
            {
                return null;
            }
            if (rules.sortQueryParameters)
            {
                kept.Sort(StringComparer.Ordinal);
            }
            return string.Join("&", kept);
        }

        private static string NormalizeTrailingSlash(string working, TrailingSlashMode mode)
        {
            switch (mode)
            {
                case TrailingSlashMode.Add:
                    return working.EndsWith("/", StringComparison.Ordinal) ? working : working + "/";
                case TrailingSlashMode.Remove:
                    if (working.Length > 1 && working.EndsWith("/", StringComparison.Ordinal))
                    {
                        string trimmed = working.TrimEnd('/');
                        return trimmed.Length == 0 ? "/" : trimmed;
                    }
                    return working;
                default:
                    return working;
            }
        }

        private static string StripFragment(string value, bool strip)
        {
            if (!strip)
            {
                return value;
            }
            int hash = value.IndexOf('#');
            if (hash >= 0)
            {
                return value.Substring(0, hash);
            }
            return value;
        }
    }
}
