// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>One answer a transport gave, with the bytes the fetcher may read.</summary>
    public sealed class CrawlHttpResponse
    {
        /// <summary>Creates an answer.</summary>
        /// <param name="statusCode">The HTTP status.</param>
        /// <param name="contentType">The content type, or null when the answer had none.</param>
        /// <param name="body">The body bytes. Not null.</param>
        /// <param name="location">The redirect target, or null when the answer is not a redirect.</param>
        /// <exception cref="ArgumentException">The status is outside 100 to 599, or the body is null.</exception>
        public CrawlHttpResponse(int statusCode, string? contentType, byte[] body, string? location)
        {
            if (statusCode < 100 || statusCode > 599)
            {
                throw new ArgumentException("An answer status must be 100 to 599.", nameof(statusCode));
            }
            if (body == null)
            {
                throw new ArgumentException("An answer needs its body bytes; use an empty array for none.", nameof(body));
            }

            this.statusCode = statusCode;
            ContentType = contentType;
            Body = body;
            Location = location;
        }

        /// <summary>The HTTP status.</summary>
        public int statusCode { get; }

        /// <summary>The content type, or null.</summary>
        public string? ContentType { get; }

        /// <summary>The body bytes as the transport read them.</summary>
        public byte[] Body { get; }

        /// <summary>The redirect target, or null.</summary>
        public string? Location { get; }
    }

    /// <summary>The transport the guarded fetcher reads through, so a test can answer without a network.</summary>
    /// <param name="uri">The absolute URL to read.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The answer.</returns>
    public delegate Task<CrawlHttpResponse> CrawlHttpHandler(Uri uri, CancellationToken cancellationToken);

    /// <summary>One page the crawler tried to read, with what it found and where it came from.</summary>
    public sealed class GuardedFetchResult
    {
        /// <summary>Creates a fetch result; the fetcher calls this.</summary>
        /// <param name="url">The URL asked for.</param>
        /// <param name="finalUrl">The URL after the one hop, or null.</param>
        /// <param name="statusCode">The HTTP status, or null when no answer was read.</param>
        /// <param name="contentType">The content type, or null.</param>
        /// <param name="body">The body text as it was read.</param>
        /// <param name="bytesRead">The bytes read.</param>
        /// <param name="truncated">True when the body was cut at the byte cap.</param>
        /// <param name="failure">Why the page could not be read, or null.</param>
        internal GuardedFetchResult(
            string url,
            string? finalUrl,
            int? statusCode,
            string? contentType,
            string body,
            long bytesRead,
            bool truncated,
            string? failure)
        {
            Url = url;
            FinalUrl = finalUrl;
            this.statusCode = statusCode;
            ContentType = contentType;
            Body = body;
            this.bytesRead = bytesRead;
            this.truncated = truncated;
            Failure = failure;
        }

        /// <summary>The URL asked for, normalized.</summary>
        public string Url { get; }

        /// <summary>The URL after the one hop, or null when no answer was read.</summary>
        public string? FinalUrl { get; }

        /// <summary>The HTTP status, or null when no answer was read.</summary>
        public int? statusCode { get; }

        /// <summary>The content type, or null.</summary>
        public string? ContentType { get; }

        /// <summary>The body text, or an empty string when there is none.</summary>
        public string Body { get; }

        /// <summary>The bytes read from the body.</summary>
        public long bytesRead { get; }

        /// <summary>True when the body was cut at the byte cap.</summary>
        public bool truncated { get; }

        /// <summary>Why the page could not be read, or null when it was read.</summary>
        public string? Failure { get; }

        /// <summary>Tells whether the answer carries an HTML page a rule can read.</summary>
        /// <returns>True for a 2xx answer with an html or xhtml content type, an html body or no content type.</returns>
        public bool IsHtml()
        {
            if (Failure != null || statusCode == null || statusCode.Value < 200 || statusCode.Value > 299)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(ContentType))
            {
                string type = ContentType!.ToLowerInvariant();
                return type.Contains("html", StringComparison.Ordinal) || type.Contains("xml", StringComparison.Ordinal);
            }

            string trimmed = Body.TrimStart();
            return trimmed.StartsWith("<", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Reads one page at a time with the crawler's safeguards: an absolute http or https URL, a host that is not
    /// loopback or private, a limited number of redirects on the same host, a byte cap, a timeout, and a typed failure
    /// instead of an exception. The transport is injected, so a test runs offline and every run over the same answers is
    /// identical.
    /// </summary>
    public sealed class GuardedFetcher
    {
        /// <summary>The default timeout for one read.</summary>
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

        /// <summary>The default byte cap for one page.</summary>
        public const int DefaultMaxBytes = 2 * 1024 * 1024;

        /// <summary>The user agent the default transport names the kit with.</summary>
        public const string DefaultUserAgent = "anointed-a11y-audit/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)";

        /// <summary>The one client the default transport uses; it never follows a redirect itself, so the guard sees it.</summary>
        private static readonly HttpClient Client = CreateClient();

        private readonly CrawlHttpHandler _handler;
        private readonly TimeSpan _timeout;
        private readonly int _maxBytes;
        private readonly int _maxRedirects;
        private readonly bool _allowPrivateHosts;

        /// <summary>Creates a fetcher over a real HTTP client.</summary>
        public GuardedFetcher()
            : this(
                (uri, cancellationToken) => ReadOverHttpAsync(uri, DefaultUserAgent, cancellationToken),
                DefaultTimeout,
                DefaultMaxBytes,
                1,
                false,
                DefaultUserAgent)
        {
        }

        /// <summary>Creates a fetcher over an injected transport, with one redirect and the private-host guard.</summary>
        /// <param name="handler">The transport. Not null.</param>
        /// <param name="timeout">The timeout for one read. More than zero.</param>
        /// <param name="maxBytes">The byte cap for one body. More than zero.</param>
        /// <exception cref="ArgumentNullException"><paramref name="handler"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The timeout or the cap is not positive.</exception>
        public GuardedFetcher(CrawlHttpHandler handler, TimeSpan timeout, int maxBytes)
            : this(handler, timeout, maxBytes, 1, false, DefaultUserAgent)
        {
        }

        /// <summary>Creates a fetcher with its own agent, redirect count and private-host choice.</summary>
        /// <param name="handler">The transport. Not null.</param>
        /// <param name="timeout">The timeout for one read. More than zero.</param>
        /// <param name="maxBytes">The byte cap for one body. More than zero.</param>
        /// <param name="maxRedirects">How many redirects one page may take, 0 to 10.</param>
        /// <param name="allowPrivateHosts">True to read a loopback, private or link-local host.</param>
        /// <param name="userAgent">The agent the real transport names itself with. Not null or blank.</param>
        /// <exception cref="ArgumentNullException"><paramref name="handler"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="userAgent"/> is null or blank.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The timeout or the byte cap is not positive, or the redirect count is outside 0 to 10.
        /// </exception>
        internal GuardedFetcher(
            CrawlHttpHandler handler,
            TimeSpan timeout,
            int maxBytes,
            int maxRedirects,
            bool allowPrivateHosts,
            string userAgent)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout), "The timeout must be positive.");
            }
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "The byte cap must be positive.");
            }
            if (maxRedirects < 0 || maxRedirects > 10)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRedirects), "The redirect count must be from 0 to 10.");
            }
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                throw new ArgumentException("A fetcher needs the user agent it names itself with.", nameof(userAgent));
            }

            _handler = handler;
            _timeout = timeout;
            _maxBytes = maxBytes;
            _maxRedirects = maxRedirects;
            _allowPrivateHosts = allowPrivateHosts;
            UserAgent = userAgent;
        }

        /// <summary>Creates a fetcher over the real HTTP client with a chosen agent and limits.</summary>
        /// <param name="userAgent">The agent the requests name themselves with. Not null or blank.</param>
        /// <param name="timeout">The timeout for one read. More than zero.</param>
        /// <param name="maxBytes">The byte cap for one body. More than zero.</param>
        /// <param name="maxRedirects">How many redirects one page may take, 0 to 10.</param>
        /// <param name="allowPrivateHosts">True to read a loopback, private or link-local host.</param>
        /// <returns>The fetcher.</returns>
        internal static GuardedFetcher Create(
            string userAgent,
            TimeSpan timeout,
            int maxBytes,
            int maxRedirects,
            bool allowPrivateHosts)
        {
            return new GuardedFetcher(
                (uri, cancellationToken) => ReadOverHttpAsync(uri, userAgent, cancellationToken),
                timeout,
                maxBytes,
                maxRedirects,
                allowPrivateHosts,
                userAgent);
        }

        /// <summary>The timeout for one read.</summary>
        public TimeSpan timeout { get { return _timeout; } }

        /// <summary>The byte cap for one body.</summary>
        public int maxBytes { get { return _maxBytes; } }

        /// <summary>The agent the requests name themselves with.</summary>
        public string UserAgent { get; }

        /// <summary>How many redirects one page may take.</summary>
        internal int maxRedirects { get { return _maxRedirects; } }

        /// <summary>Reads one page.</summary>
        /// <param name="url">The absolute http or https URL.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The answer, or a typed failure when the guard refused it or the read failed.</returns>
        /// <exception cref="ArgumentException">The URL is blank or is not http or https.</exception>
        public async Task<GuardedFetchResult> FetchAsync(string url, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A fetch needs a URL.", nameof(url));
            }

            string normalized;
            Uri start;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out start!))
            {
                throw new ArgumentException("The URL '" + url + "' is not an absolute URL.", nameof(url));
            }
            if (!string.Equals(start.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(start.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                throw new ArgumentException("The URL '" + url + "' is not http or https.", nameof(url));
            }
            normalized = UrlGuard.Normalize(url);

            if (!_allowPrivateHosts && UrlGuard.IsBlockedAddress(start.Host))
            {
                return Failed(normalized, "The host " + start.Host + " is a loopback or private address, so the crawler will not read it.");
            }

            CrawlHttpResponse answer;
            try
            {
                using (CancellationTokenSource timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    timeoutSource.CancelAfter(_timeout);
                    answer = await _handler(start, timeoutSource.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogMessage.Error("A11yAudit fetch of " + normalized + " timed out.", exception);
                return Failed(normalized, "The page did not answer within " + (int)_timeout.TotalSeconds + " seconds.");
            }
            catch (HttpRequestException exception)
            {
                LogMessage.Error("A11yAudit fetch of " + normalized + " failed.", exception);
                return Failed(normalized, "The request failed: " + exception.Message);
            }

            if (answer == null)
            {
                return Failed(normalized, "The transport returned no answer.");
            }

            int hops = 0;
            while (IsRedirect(answer.statusCode))
            {
                if (hops >= _maxRedirects)
                {
                    return Failed(normalized, "The page redirected more than " + _maxRedirects + " times, so the crawler stopped.");
                }
                if (string.IsNullOrWhiteSpace(answer.Location))
                {
                    return Failed(normalized, "The page redirected (HTTP " + answer.statusCode + ") without a Location header.");
                }

                Uri target;
                if (!Uri.TryCreate(start, answer.Location, out target!))
                {
                    return Failed(normalized, "The redirect target '" + answer.Location + "' is not a URL.");
                }
                if (!_allowPrivateHosts && UrlGuard.IsBlockedAddress(target.Host))
                {
                    return Failed(normalized, "The redirect goes to the loopback or private host " + target.Host + ", so the crawler stopped.");
                }
                if (!string.Equals(target.Host, start.Host, StringComparison.OrdinalIgnoreCase))
                {
                    return Failed(normalized, "The redirect leaves " + start.Host + " for " + target.Host + ", so the crawler stopped after one hop.");
                }

                try
                {
                    using (CancellationTokenSource hopTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        hopTimeout.CancelAfter(_timeout);
                        answer = await _handler(target, hopTimeout.Token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
                {
                    LogMessage.Error("A11yAudit fetch of the redirect target " + target + " timed out.", exception);
                    return Failed(normalized, "The redirect target did not answer within " + (int)_timeout.TotalSeconds + " seconds.");
                }
                catch (HttpRequestException exception)
                {
                    LogMessage.Error("A11yAudit fetch of the redirect target " + target + " failed.", exception);
                    return Failed(normalized, "The redirect target failed: " + exception.Message);
                }

                if (answer == null)
                {
                    return Failed(normalized, "The transport returned no answer.");
                }

                normalized = UrlGuard.Normalize(target.AbsoluteUri);
                hops++;
            }

            byte[] body = answer.Body;
            bool truncated = body.Length > _maxBytes;
            int length = truncated ? _maxBytes : body.Length;
            string text = Encoding.UTF8.GetString(body, 0, length);

            return new GuardedFetchResult(
                normalized,
                normalized,
                answer.statusCode,
                answer.ContentType,
                text,
                length,
                truncated,
                answer.statusCode >= 200 && answer.statusCode <= 299
                    ? null
                    : "The page answered HTTP " + answer.statusCode + ".");
        }

        /// <summary>Tells whether a status is a redirect the crawler may follow once.</summary>
        /// <param name="statusCode">The HTTP status.</param>
        /// <returns>True for 301, 302, 303, 307 and 308.</returns>
        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
        }

        /// <summary>Builds a typed failure with no answer.</summary>
        /// <param name="url">The URL asked for.</param>
        /// <param name="failure">Why the read failed.</param>
        /// <returns>The failure result.</returns>
        private static GuardedFetchResult Failed(string url, string failure)
        {
            return new GuardedFetchResult(url, null, null, null, string.Empty, 0, false, failure);
        }

        /// <summary>Creates the client the default transport reads through.</summary>
        /// <returns>The client, with redirects off and a guard-friendly agent.</returns>
        private static HttpClient CreateClient()
        {
            HttpClientHandler handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                AutomaticDecompression = DecompressionMethods.All
            };
            return new HttpClient(handler)
            {
                Timeout = System.Threading.Timeout.InfiniteTimeSpan
            };
        }

        /// <summary>Reads one answer over HTTP with the guard's own cap and timeout.</summary>
        /// <param name="uri">The absolute URL to read.</param>
        /// <param name="userAgent">The agent the request names itself with.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The answer.</returns>
        private static async Task<CrawlHttpResponse> ReadOverHttpAsync(Uri uri, string userAgent, CancellationToken cancellationToken)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri))
            using (HttpResponseMessage response = await Client
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
                string? location = response.Headers.Location == null ? null : response.Headers.Location.ToString();
                byte[] body = Array.Empty<byte>();
                if (response.Content != null)
                {
                    using (Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                    using (MemoryStream buffer = new MemoryStream())
                    {
                        byte[] chunk = new byte[16384];
                        int read;
                        while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
                        {
                            buffer.Write(chunk, 0, read);
                            if (buffer.Length >= DefaultMaxBytes * 2)
                            {
                                // The fetcher caps the body; this only stops an endless stream from filling memory.
                                break;
                            }
                        }

                        body = buffer.ToArray();
                    }
                }

                string? contentType = null;
                if (response.Content != null && response.Content.Headers.ContentType != null)
                {
                    contentType = response.Content.Headers.ContentType.ToString();
                }

                return new CrawlHttpResponse((int)response.StatusCode, contentType, body, location);
            }
        }
    }
}
