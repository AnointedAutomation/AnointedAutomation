// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;
using System.Text;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// The host guard and URL normalizer the crawler checks every hop with. A crawl must never reach a private or
    /// loopback address, and two spellings of one page must be fetched once, or the report depends on link order.
    /// </summary>
    public static class UrlGuard
    {
        /// <summary>Tells whether a host is a loopback, private, link-local or unspecified address.</summary>
        /// <param name="host">The host name or IP literal.</param>
        /// <returns>True when the crawler must not fetch it.</returns>
        /// <exception cref="ArgumentException"><paramref name="host"/> is null or blank.</exception>
        public static bool IsBlockedAddress(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("A host guard needs a host.", nameof(host));
            }

            string trimmed = host.Trim().Trim('[', ']');
            if (IsLocalhostName(trimmed))
            {
                return true;
            }

            IPAddress address;
            if (!IPAddress.TryParse(trimmed, out address!))
            {
                return false;
            }

            if (IPAddress.IsLoopback(address))
            {
                return true;
            }

            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return IsBlockedIPv4(address.GetAddressBytes());
            }

            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                return IsBlockedIPv6(address);
            }

            return false;
        }

        /// <summary>
        /// Turns a link into the absolute URL the crawler stores, so two spellings of one page fetch once: the fragment
        /// is dropped, the host is lower case and a default port is removed.
        /// </summary>
        /// <param name="url">The absolute URL to normalize.</param>
        /// <returns>The normalized absolute URL.</returns>
        /// <exception cref="ArgumentException">The URL is blank or is not an absolute http or https URL.</exception>
        public static string Normalize(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A URL is needed.", nameof(url));
            }

            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri!))
            {
                throw new ArgumentException("The URL '" + url + "' is not an absolute URL.", nameof(url));
            }
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                throw new ArgumentException("The URL '" + url + "' is not http or https.", nameof(url));
            }

            UriBuilder builder = new UriBuilder(uri)
            {
                Fragment = string.Empty,
                Host = uri.Host.ToLowerInvariant(),
                Port = uri.IsDefaultPort ? -1 : uri.Port
            };
            return builder.Uri.AbsoluteUri;
        }

        /// <summary>Resolves a link found in a page against the page URL.</summary>
        /// <param name="baseUrl">The absolute URL of the page that holds the link.</param>
        /// <param name="href">The href value, which may be relative.</param>
        /// <returns>The normalized absolute URL, or null when the link is not a page the crawler may fetch.</returns>
        /// <exception cref="ArgumentException"><paramref name="baseUrl"/> or <paramref name="href"/> is null or blank.</exception>
        public static string? ResolveLink(string baseUrl, string href)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new ArgumentException("A link needs the page it was found on.", nameof(baseUrl));
            }
            if (string.IsNullOrWhiteSpace(href))
            {
                throw new ArgumentException("A link needs its href.", nameof(href));
            }

            Uri baseUri = new Uri(baseUrl, UriKind.Absolute);
            Uri target;
            if (!Uri.TryCreate(baseUri, href.Trim(), out target!))
            {
                return null;
            }
            if (!string.Equals(target.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(target.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                return null;
            }
            if (IsBlockedAddress(target.Host))
            {
                return null;
            }
            if (!string.Equals(target.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            if (!IsPageLike(target))
            {
                return null;
            }

            return Normalize(target.AbsoluteUri);
        }

        /// <summary>Escapes a URL for a plain-text report, so a query cannot break the line.</summary>
        /// <param name="url">The URL to escape.</param>
        /// <returns>The URL without control characters.</returns>
        internal static string Readable(string url)
        {
            StringBuilder text = new StringBuilder(url.Length);
            for (int i = 0; i < url.Length; i++)
            {
                text.Append(char.IsControl(url[i]) ? ' ' : url[i]);
            }

            return text.ToString();
        }

        /// <summary>Tells whether a byte is between two bounds, inclusive.</summary>
        /// <param name="value">The byte to test.</param>
        /// <param name="low">The lower bound.</param>
        /// <param name="high">The upper bound.</param>
        /// <returns>True when the byte is in range.</returns>
        private static bool InRange(byte value, byte low, byte high)
        {
            return value >= low && value <= high;
        }

        /// <summary>Tells whether an IPv4 address is in a loopback, private, link-local or reserved range.</summary>
        /// <param name="bytes">The four address bytes.</param>
        /// <returns>True when the crawler must not fetch it.</returns>
        private static bool IsBlockedIPv4(byte[] bytes)
        {
            byte first = bytes[0];
            byte second = bytes[1];
            if (first == 0 || first == 10 || first == 127)
            {
                return true;
            }
            if (first == 169)
            {
                return second == 254;
            }
            if (first == 172)
            {
                return InRange(second, 16, 31);
            }
            if (first == 192)
            {
                return second == 168;
            }
            if (first == 100)
            {
                return InRange(second, 64, 127);
            }

            return false;
        }

        /// <summary>Tells whether an IPv6 address is link-local, site-local, unique-local or unspecified.</summary>
        /// <param name="address">The parsed IPv6 address.</param>
        /// <returns>True when the crawler must not fetch it.</returns>
        private static bool IsBlockedIPv6(IPAddress address)
        {
            return address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6UniqueLocal
                || address.Equals(IPAddress.IPv6Any);
        }

        /// <summary>Tells whether a host name is localhost or one of its subdomains.</summary>
        /// <param name="host">The trimmed host name.</param>
        /// <returns>True for localhost and names ending in <c>.localhost</c>.</returns>
        private static bool IsLocalhostName(string host)
        {
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tells whether a URL looks like an HTML page rather than a file the audit cannot read.</summary>
        /// <param name="uri">The URL to read.</param>
        /// <returns>True when the path has no file extension, or an html, htm or xhtml one.</returns>
        private static bool IsPageLike(Uri uri)
        {
            string path = uri.AbsolutePath;
            int slash = path.LastIndexOf('/');
            string last = slash < 0 ? path : path.Substring(slash + 1);
            int dot = last.LastIndexOf('.');
            if (dot <= 0)
            {
                return true;
            }

            string extension = last.Substring(dot + 1).ToLowerInvariant();
            return string.Equals(extension, "html", StringComparison.Ordinal)
                || string.Equals(extension, "htm", StringComparison.Ordinal)
                || string.Equals(extension, "xhtml", StringComparison.Ordinal)
                || string.Equals(extension, "php", StringComparison.Ordinal)
                || string.Equals(extension, "asp", StringComparison.Ordinal);
        }
    }
}
