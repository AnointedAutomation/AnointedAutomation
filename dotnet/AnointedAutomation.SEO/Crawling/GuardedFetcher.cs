// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>
    /// The one guarded GET the Anointed Automation packages share: every hop passes the host guard, redirects are
    /// followed one hop at a time and capped, a body is read only to the byte cap, and a slow answer is cut by the
    /// timeout. Answers are cached per URL, Accept value and byte cap, so a page and its link check share one request
    /// and a small cap never hands its cut body to a caller that asked for more. A caller that cancels stops only its
    /// own wait, because the shared request runs on no caller's token. Dispose it to release the handler it created.
    /// </summary>
    public sealed class GuardedFetcher : IDisposable
    {
        private readonly ConcurrentDictionary<string, Lazy<Task<FetchAnswer>>> cache = new ConcurrentDictionary<string, Lazy<Task<FetchAnswer>>>(StringComparer.Ordinal);
        private readonly HttpClient client;
        private readonly GuardedFetchOptions options;
        private bool disposed;

        /// <summary>Creates a fetcher and, when the options carry no handler, the guarded handler it owns.</summary>
        /// <param name="options">The caps, the timeout, the User-Agent and the host policy.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public GuardedFetcher(GuardedFetchOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            this.options = options;
            HttpMessageHandler? supplied = options.Handler;
            bool ownsHandler = supplied == null;
            HttpMessageHandler handler;
            if (supplied == null)
            {
                handler = AnointedAutomation.Shared.HostGuard.CreateHandler(options.allowPrivateHosts, options.ResolveHost, null);
            }
            else
            {
                handler = supplied;
            }
            client = new HttpClient(handler, ownsHandler);
            client.Timeout = options.timeout;
        }

        /// <summary>
        /// The host guard's answer for a target, without making a request: null when it may be fetched, else the reason
        /// it may not. A resolver failure is a reason, never a silent pass.
        /// </summary>
        /// <param name="url">The URL to judge.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>Null when the target may be requested; the guard's reason otherwise.</returns>
        public async Task<string?> BlockedReasonAsync(string url, CancellationToken cancellationToken)
        {
            if (options.allowPrivateHosts)
            {
                return null;
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                return "The target is not an absolute http or https URL.";
            }
            Uri parsed = new Uri(url);
            string host = parsed.DnsSafeHost.Trim('[', ']');
            try
            {
                await ResolveGuardedAsync(host, cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (HttpRequestException exception)
            {
                LogMessage.Warning("The guarded fetch refused the host " + host + ".", exception);
                return Describe(exception);
            }
        }

        /// <summary>Releases the handler this fetcher created; a caller-supplied handler is left alone.</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            client.Dispose();
        }

        /// <summary>Requests a URL and follows its redirects, up to the redirect cap, guarding every hop.</summary>
        /// <param name="url">The absolute http or https URL.</param>
        /// <param name="accept">The <c>Accept</c> value to send, or null for none.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The answer; a refused or failed request is reported in the answer, never thrown.</returns>
        public Task<FetchAnswer> GetAsync(string url, string? accept, CancellationToken cancellationToken)
        {
            return GetAsync(url, accept, options.maxBytes, cancellationToken);
        }

        /// <summary>Requests a URL with a body cap of its own, for a file whose cap differs from the page cap.</summary>
        /// <param name="url">The absolute http or https URL.</param>
        /// <param name="accept">The <c>Accept</c> value to send, or null for none.</param>
        /// <param name="maxBytes">The most body bytes this answer may carry.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The answer; a refused or failed request is reported in the answer, never thrown.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxBytes"/> is not positive.</exception>
        public async Task<FetchAnswer> GetAsync(string url, string? accept, int maxBytes, CancellationToken cancellationToken)
        {
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "maxBytes must be positive.");
            }
            string current = url;
            for (int hop = 0; hop <= options.maxRedirects; hop++)
            {
                FetchAnswer answer = await SingleAsync(current, accept, maxBytes, url, cancellationToken).ConfigureAwait(false);
                if (answer.blocked)
                {
                    return answer;
                }
                if (answer.Failure != null)
                {
                    return answer;
                }
                if (answer.statusCode == null)
                {
                    return FetchAnswer.Failed(url, "The request for " + current + " returned no HTTP status.");
                }
                if (IsRedirect(answer.statusCode.Value) && answer.Location != null)
                {
                    current = answer.Location;
                    continue;
                }
                return FetchAnswer.Followed(
                    new FetchDetails
                    {
                        StatusCode = answer.statusCode.Value,
                        Body = answer.Body,
                        ContentType = answer.ContentType,
                        Vary = answer.Vary,
                        XRobotsTag = answer.XRobotsTag,
                        Truncated = answer.truncated,
                        BytesRead = answer.bytesRead,
                    },
                    url,
                    current,
                    hop);
            }
            return FetchAnswer.Failed(url, "The request was redirected more than " + options.maxRedirects + " times.");
        }

        /// <summary>
        /// Requests many URLs with a bounded number in flight at once, and returns the answers in the order the URLs
        /// were given, whatever order they finished in.
        /// </summary>
        /// <param name="urls">The absolute http or https URLs.</param>
        /// <param name="concurrency">How many requests may be in flight at once, from 1 to 16.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <returns>One answer per URL, in input order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="urls"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="concurrency"/> is outside 1 to 16.</exception>
        public async Task<IReadOnlyList<FetchAnswer>> GetManyAsync(IReadOnlyList<string> urls, int concurrency, CancellationToken cancellationToken)
        {
            if (urls == null)
            {
                throw new ArgumentNullException(nameof(urls));
            }
            if (concurrency < 1 || concurrency > 16)
            {
                throw new ArgumentOutOfRangeException(nameof(concurrency), "concurrency must be from 1 to 16.");
            }
            FetchAnswer[] answers = new FetchAnswer[urls.Count];
            using (SemaphoreSlim gate = new SemaphoreSlim(concurrency, concurrency))
            {
                Task[] workers = new Task[urls.Count];
                for (int i = 0; i < urls.Count; i++)
                {
                    int index = i;
                    workers[index] = FetchOneAsync(index, urls[index], gate, answers, cancellationToken);
                }
                await Task.WhenAll(workers).ConfigureAwait(false);
            }
            return answers;
        }

        /// <summary>Requests a URL without following a redirect, so the caller sees the <c>3xx</c> and its target.</summary>
        /// <param name="url">The absolute http or https URL.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The answer; a refused or failed request is reported in the answer, never thrown.</returns>
        public Task<FetchAnswer> GetOnceAsync(string url, CancellationToken cancellationToken)
        {
            return GetOnceAsync(url, null, options.maxBytes, cancellationToken);
        }

        /// <summary>Requests a URL without following a redirect, with a body cap of its own.</summary>
        /// <param name="url">The absolute http or https URL.</param>
        /// <param name="accept">The <c>Accept</c> value to send, or null for none.</param>
        /// <param name="maxBytes">The most body bytes this answer may carry.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The answer; a refused or failed request is reported in the answer, never thrown.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxBytes"/> is not positive.</exception>
        public Task<FetchAnswer> GetOnceAsync(string url, string? accept, int maxBytes, CancellationToken cancellationToken)
        {
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "maxBytes must be positive.");
            }
            return SingleAsync(url, accept, maxBytes, url, cancellationToken);
        }

        /// <summary>The exception message, plus the inner one when there is one, for a finding or a resource row.</summary>
        private static string Describe(Exception exception)
        {
            Exception? inner = exception.InnerException;
            return inner == null ? exception.Message : exception.Message + " (" + inner.Message + ")";
        }

        /// <summary>
        /// Drops the one cache entry this caller awaited, so a newer healthy entry another caller added under the same
        /// key is left alone.
        /// </summary>
        private void Drop(string key, Lazy<Task<FetchAnswer>> entry)
        {
            cache.TryRemove(new KeyValuePair<string, Lazy<Task<FetchAnswer>>>(key, entry));
        }

        /// <summary>
        /// Drops this caller's entry only when the shared request behind it has already ended, because a request that is
        /// still running is still the answer for the other waiters.
        /// </summary>
        private void DropIfFinished(string key, Lazy<Task<FetchAnswer>> entry)
        {
            if (entry.IsValueCreated && entry.Value.IsCompleted)
            {
                Drop(key, entry);
            }
        }

        private async Task FetchOneAsync(int index, string url, SemaphoreSlim gate, FetchAnswer[] answers, CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                answers[index] = await GetAsync(url, null, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        private static string? GetJoinedHeader(HttpResponseMessage response, string name)
        {
            return response.Headers.TryGetValues(name, out IEnumerable<string>? values) ? string.Join(", ", values) : null;
        }

        private static string? GetRedirectLocation(HttpResponseMessage response, int statusCode, string url)
        {
            if (!IsRedirect(statusCode))
            {
                return null;
            }
            Uri? location = response.Headers.Location;
            if (location == null)
            {
                return null;
            }
            Uri next = location.IsAbsoluteUri ? location : new Uri(new Uri(url), location);
            return next.ToString();
        }

        private static bool IsAbsoluteHttpUrl(string? url)
        {
            Uri? parsed;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed))
            {
                return false;
            }
            return string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);
        }

        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
        }

        /// <summary>The URL without its query string and fragment, so a token in the query never reaches a log line.</summary>
        private static string LoggableUrl(string url)
        {
            Uri? parsed;
            if (Uri.TryCreate(url, UriKind.Absolute, out parsed))
            {
                return parsed.GetLeftPart(UriPartial.Path);
            }

            return "an unparseable URL";
        }

        /// <summary>
        /// Reads a body only up to the byte limit, so an oversized answer is never buffered whole. One more byte is
        /// probed at the limit, so a body cut there is flagged as truncated instead of passing as complete.
        /// </summary>
        private static async Task<CappedBody> ReadCappedAsync(HttpContent content, int maxBytes, CancellationToken cancellationToken)
        {
            using (Stream stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            {
                using (MemoryStream buffer = new MemoryStream())
                {
                    byte[] chunk = new byte[8192];
                    while (buffer.Length < maxBytes)
                    {
                        int want = (int)Math.Min(chunk.Length, maxBytes - buffer.Length);
                        int read = await stream.ReadAsync(chunk.AsMemory(0, want), cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            break;
                        }
                        await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    }
                    bool truncated = false;
                    if (buffer.Length >= maxBytes)
                    {
                        int extra = await stream.ReadAsync(chunk.AsMemory(0, 1), cancellationToken).ConfigureAwait(false);
                        truncated = extra > 0;
                    }
                    return new CappedBody(Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length), truncated, buffer.Length);
                }
            }
        }

        /// <summary>Reads the status, redirect, body and headers of one response after re-checking any followed target.</summary>
        private async Task<FetchAnswer> ReadResponseAsync(HttpResponseMessage response, string url, int maxBytes, CancellationToken cancellationToken)
        {
            string? followed = UnguardedTarget(response, url);
            if (followed != null)
            {
                string? followedReason = await BlockedReasonAsync(followed, cancellationToken).ConfigureAwait(false);
                if (followedReason != null)
                {
                    return FetchAnswer.Blocked(followed, followedReason);
                }
            }
            int statusCode = (int)response.StatusCode;
            string? location = GetRedirectLocation(response, statusCode, url);
            string? body = null;
            long bytesRead = 0;
            bool truncated = false;
            if (statusCode == 200)
            {
                CappedBody capped = await ReadCappedAsync(response.Content, maxBytes, cancellationToken).ConfigureAwait(false);
                body = capped.Text;
                bytesRead = capped.bytesRead;
                truncated = capped.truncated;
            }
            MediaTypeHeaderValue? mediaType = response.Content.Headers.ContentType;
            string? contentType = mediaType == null ? null : mediaType.ToString();
            string? vary = GetJoinedHeader(response, "Vary");
            string? xRobotsTag = GetJoinedHeader(response, "X-Robots-Tag");
            return FetchAnswer.Once(
                new FetchDetails
                {
                    StatusCode = statusCode,
                    Location = location,
                    Body = body,
                    ContentType = contentType,
                    Vary = vary,
                    XRobotsTag = xRobotsTag,
                    Truncated = truncated,
                    BytesRead = bytesRead,
                },
                url,
                url);
        }

        /// <summary>
        /// Resolves a host and refuses the answer when any address is not public. The default handler calls this again
        /// from its connect callback, so a name that rebinds between the pre-check and the connection still cannot
        /// reach a private address.
        /// </summary>
        /// <param name="host">The host name or literal address.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The addresses that may be connected to.</returns>
        /// <exception cref="HttpRequestException">The host is private, unresolvable or has no addresses.</exception>
        private Task<IReadOnlyList<IPAddress>> ResolveGuardedAsync(string host, CancellationToken cancellationToken)
        {
            return AnointedAutomation.Shared.HostGuard.ResolveAsync(host, options.allowPrivateHosts, options.ResolveHost, cancellationToken);
        }

        /// <summary>
        /// Sends one GET without following a redirect. The host guard runs first, and a handler that followed a
        /// redirect itself is caught because its final URI is guarded before the body is trusted. The answer names the
        /// hop URL as its requested URL; a caller that asked for another URL gets a copy that names its own.
        /// </summary>
        private async Task<FetchAnswer> SendOnceAsync(string url, string? accept, int maxBytes, CancellationToken cancellationToken)
        {
            string? reason = await BlockedReasonAsync(url, cancellationToken).ConfigureAwait(false);
            if (reason != null)
            {
                return FetchAnswer.Blocked(url, reason);
            }
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.TryAddWithoutValidation("User-Agent", options.UserAgent);
                    if (accept != null)
                    {
                        request.Headers.TryAddWithoutValidation("Accept", accept);
                    }
                    using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                    {
                        return await ReadResponseAsync(response, url, maxBytes, cancellationToken).ConfigureAwait(false);
                    }
                }
            }
            catch (HttpRequestException exception)
            {
                LogMessage.Warning("The guarded fetch of " + LoggableUrl(url) + " failed.", exception);
                return FetchAnswer.Failed(url, Describe(exception));
            }
            catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogMessage.Warning("The guarded fetch of " + LoggableUrl(url) + " timed out.", exception);
                return FetchAnswer.Failed(url, "The request timed out: " + Describe(exception));
            }
            catch (IOException exception)
            {
                LogMessage.Warning("The guarded fetch of " + LoggableUrl(url) + " failed while reading the response.", exception);
                return FetchAnswer.Failed(url, Describe(exception));
            }
        }

        /// <summary>
        /// One shared single-hop request. The cache key holds the URL, the Accept value and the byte cap, because the
        /// body depends on all three, so a link check with a small cap cannot replay a cut body to the page crawl. The
        /// answer is stored with its own URL as the requested URL and each caller gets a copy that names the URL it
        /// asked for. The shared request runs on no caller's token: a caller that cancels stops waiting and leaves the
        /// request for the other waiters, so no caller gets a cancellation it never asked for. A redirect or failed
        /// answer is not kept, so a later caller makes a real request instead of inheriting an answer that belongs to
        /// another request.
        /// </summary>
        private async Task<FetchAnswer> SingleAsync(string url, string? accept, int maxBytes, string requestedUrl, CancellationToken cancellationToken)
        {
            // A caller that is already cancelled never joins a request, so its own cancellation always surfaces even
            // when a shared answer is ready to hand out.
            cancellationToken.ThrowIfCancellationRequested();
            string key = (accept == null ? string.Empty : accept)
                + "\n"
                + maxBytes.ToString(CultureInfo.InvariantCulture)
                + "\n"
                + url;
            Lazy<Task<FetchAnswer>> entry = cache.GetOrAdd(
                key,
                ignored => new Lazy<Task<FetchAnswer>>(
                    // The shared request belongs to no single caller, so it runs on no caller's token. The timeout still
                    // bounds it, and each caller's own token stops that caller's wait below.
                    () => SendOnceAsync(url, accept, maxBytes, CancellationToken.None),
                    LazyThreadSafetyMode.ExecutionAndPublication));
            FetchAnswer answer;
            try
            {
                answer = await entry.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The caller stopped waiting. While the shared request is still running it serves the other waiters, so
                // its entry stays; an entry whose own request has already ended is dropped, so no later caller
                // inherits it.
                DropIfFinished(key, entry);
                throw;
            }
            if (answer.Location != null || (!answer.blocked && answer.Failure != null))
            {
                // A redirect hop is asked for again on the next request instead of being replayed from the cache, so a
                // self-redirect still makes a new request each time and the redirect cap counts real requests. A
                // failed request is not kept either, because a retry deserves a real attempt.
                Drop(key, entry);
            }
            return answer.WithRequestedUrl(requestedUrl);
        }

        /// <summary>
        /// Catches a handler that followed a redirect itself: when the response came from another URI, that URI gets
        /// the same guard before the body is trusted.
        /// </summary>
        private static string? UnguardedTarget(HttpResponseMessage response, string requested)
        {
            HttpRequestMessage? sent = response.RequestMessage;
            if (sent == null)
            {
                return null;
            }
            Uri? finalUri = sent.RequestUri;
            if (finalUri == null)
            {
                return null;
            }
            string value = finalUri.ToString();
            return string.Equals(value, requested, StringComparison.Ordinal) ? null : value;
        }

        private readonly struct CappedBody
        {
            internal CappedBody(string text, bool truncated, long bytesRead)
            {
                Text = text;
                this.truncated = truncated;
                this.bytesRead = bytesRead;
            }

            internal long bytesRead { get; }

            internal string Text { get; }

            internal bool truncated { get; }
        }
    }
}
