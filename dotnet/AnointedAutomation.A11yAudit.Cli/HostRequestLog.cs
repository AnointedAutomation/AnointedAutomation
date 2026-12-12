// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Crawl;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>
    /// Counts the requests a run sends, per host, and writes the run log: one line per host with the requests sent, the
    /// pages read, the pacing and the paths robots.txt kept out, so a saved log shows that a crawl touched no other host
    /// and how it paced itself (issue #998). The count reads the transport, not the crawl, so a redirect hop is counted as the second
    /// request it is.
    /// </summary>
    internal sealed class HostRequestLog
    {
        private readonly SortedDictionary<string, int> _requests = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Wraps a transport, so every request the guarded fetcher sends is counted on its host.</summary>
        /// <param name="transport">The transport to wrap. Not null.</param>
        /// <returns>The counting transport, which counts a request before the transport answers it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transport"/> is null.</exception>
        internal CrawlHttpHandler Wrap(CrawlHttpHandler transport)
        {
            if (transport == null)
            {
                throw new ArgumentNullException(nameof(transport));
            }

            return (uri, cancellationToken) =>
            {
                Count(uri.Host);
                return transport(uri, cancellationToken);
            };
        }

        /// <summary>Adds one request to the count of a host.</summary>
        /// <param name="host">The host the request went to. Not null or blank.</param>
        /// <exception cref="ArgumentException"><paramref name="host"/> is null or blank.</exception>
        internal void Count(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("A request log needs the host a request went to.", nameof(host));
            }

            int count;
            if (!_requests.TryGetValue(host, out count))
            {
                count = 0;
            }

            _requests[host] = count + 1;
        }

        /// <summary>How many requests went to one host.</summary>
        /// <param name="host">The host to read. Not null or blank.</param>
        /// <returns>The count, or 0 when no request went there.</returns>
        /// <exception cref="ArgumentException"><paramref name="host"/> is null or blank.</exception>
        internal int CountFor(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("A request log needs the host to read.", nameof(host));
            }

            int count;
            return _requests.TryGetValue(host, out count) ? count : 0;
        }

        /// <summary>
        /// Writes one line per host, in host order, with the requests sent, the pages read and the pacing. The host the
        /// audit started from also names the paths robots.txt kept out, because its robots.txt is the file the crawl obeyed.
        /// </summary>
        /// <remarks>
        /// The line names the delay the run used, so a saved log shows how the crawl paced itself: the millisecond wait
        /// before each page after the first, or that it sent requests back to back (issue #998 asks for this).
        /// </remarks>
        /// <param name="writer">Where the lines go. Not null.</param>
        /// <param name="site">The run to describe. Not null.</param>
        /// <param name="delayMs">The milliseconds the crawl waited between two page reads. Zero for no wait.</param>
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> or <paramref name="site"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delayMs"/> is negative.</exception>
        internal void Write(TextWriter writer, A11ySiteResult site, int delayMs)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }
            if (delayMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(delayMs), "A delay cannot be negative.");
            }

            if (_requests.Count == 0)
            {
                writer.WriteLine("anointed-a11y-audit: 0 requests sent; the guard refused every URL, so no host was read.");
                return;
            }

            Dictionary<string, int> pages = PagesPerHost(site);
            string startHost = StartHost(site);

            foreach (KeyValuePair<string, int> host in _requests)
            {
                int read;
                if (!pages.TryGetValue(host.Key, out read))
                {
                    read = 0;
                }

                string line = "anointed-a11y-audit: " + host.Key + ": " + Plural(host.Value, "request")
                    + ", " + Plural(read, "page") + " read";
                if (string.Equals(host.Key, startHost, StringComparison.OrdinalIgnoreCase))
                {
                    line += ", " + Plural(site.pagesSkippedByRobots, "path") + " kept out by robots.txt";
                }

                writer.WriteLine(line + ", " + Pacing(delayMs) + ".");
            }
        }

        /// <summary>Counts the pages of the run per host.</summary>
        /// <param name="site">The run to read.</param>
        /// <returns>One count per host that has a page.</returns>
        private static Dictionary<string, int> PagesPerHost(A11ySiteResult site)
        {
            Dictionary<string, int> pages = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < site.Pages.Count; i++)
            {
                string host = HostOf(site.Pages[i].Url);
                if (host.Length == 0)
                {
                    continue;
                }

                int count;
                if (!pages.TryGetValue(host, out count))
                {
                    count = 0;
                }

                pages[host] = count + 1;
            }

            return pages;
        }

        /// <summary>Reads the host the audit started from.</summary>
        /// <param name="site">The run to read.</param>
        /// <returns>The host, or an empty string when the site URL names none.</returns>
        private static string StartHost(A11ySiteResult site)
        {
            Uri start;
            if (!Uri.TryCreate(site.SiteUrl, UriKind.Absolute, out start!))
            {
                return string.Empty;
            }

            return start.Host;
        }

        /// <summary>Reads the host of a page URL.</summary>
        /// <param name="url">The page URL.</param>
        /// <returns>The host, or an empty string when the URL names none.</returns>
        private static string HostOf(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri!))
            {
                return string.Empty;
            }

            return uri.Host;
        }

        /// <summary>Describes the delay the run used, so the log shows how the crawl paced itself.</summary>
        /// <param name="delayMs">The milliseconds the crawl waited between two page reads. Zero for no wait.</param>
        /// <returns>The pacing, for example <c>250 ms delay between pages</c> or <c>no delay between requests</c>.</returns>
        private static string Pacing(int delayMs)
        {
            if (delayMs == 0)
            {
                return "no delay between requests";
            }

            return delayMs.ToString(CultureInfo.InvariantCulture) + " ms delay between pages";
        }

        /// <summary>Writes a count with its noun in the singular or the plural.</summary>
        /// <param name="count">The count.</param>
        /// <param name="noun">The noun, in the singular.</param>
        /// <returns>The count and the noun, for example <c>1 request</c> or <c>4 requests</c>.</returns>
        private static string Plural(int count, string noun)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }
    }
}
