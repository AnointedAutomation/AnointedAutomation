// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// Ships every <see cref="LogMessage"/> to the Anointed log ingest (POST {BaseUrl}/api/client/logs with the
    /// x-client-api-key header). Apps use this instead of writing their own sender.
    /// <para>
    /// Logging never waits on it: the <see cref="LogMessage.LogAdded"/> handler only appends to a bounded in-memory queue
    /// (the oldest entry is dropped and counted when full), after the shared <see cref="LogStoreThrottle"/> suppresses
    /// repeats. A background loop posts up to <see cref="ApiLogShipperOptions.batchSize"/> entries every
    /// <see cref="ApiLogShipperOptions.flushInterval"/>, or early when a full batch waits. Debug and Trace are not shipped.
    /// </para>
    /// <para>
    /// Answers: 2xx sent; 400 and 413 (and any other 4xx except 401, 403, 408 and 429) drop that batch and write it once
    /// to standard error; 401 and 403 are a configuration error, reported once at Critical on standard error while the
    /// shipper keeps retrying at <see cref="ApiLogShipperOptions.backoffMax"/>; 408, 429, 5xx, network errors and timeouts
    /// put the batch back in front and retry with backoff. This is the only retry layer: do not add a retry handler to
    /// the HttpClient. The shipper's own reports go to standard error, never back into <see cref="LogMessage"/>, and
    /// anything logged while the shipper is sending (for example by an HttpClient handler) is never queued.
    /// </para>
    /// <code>
    /// ApiLogShipper shipper = new ApiLogShipper(new ApiLogShipperOptions(baseUrl, clientKey) { Redact = SecretRedactor.Redact }, httpClient);
    /// shipper.Start(appStopping);
    /// ...
    /// await shipper.StopAsync(TimeSpan.FromSeconds(5));
    /// </code>
    /// </summary>
    public sealed class ApiLogShipper : IDisposable
    {
        /// <summary>The header that carries the client API key.</summary>
        public const string ApiKeyHeader = "x-client-api-key";

        private const int MaxRejectedBatchPreviewLength = 500;

        private const string ReportPrefix = "[AnointedAutomation.Logging.ApiLogShipper] ";

        /// <summary>The ingest route under the base URL.</summary>
        public const string Route = "api/client/logs";

        // True on the async flow that sends batches, so logs raised there (the shipper's HTTP calls) never loop back in.
        private static readonly AsyncLocal<bool> ShippingFlow = new AsyncLocal<bool>();

        private readonly bool _ownsHttpClient;

        private readonly SemaphoreSlim _batchReady = new SemaphoreSlim(0, 1);

        private readonly Uri _endpoint;

        private readonly object _gate = new object();

        private readonly HttpClient _httpClient;

        private readonly ApiLogShipperOptions _options;

        private readonly LinkedList<ShippedEntry> _queue = new LinkedList<ShippedEntry>();

        private readonly Action<string> _report;

        private readonly LogStoreThrottle _throttle;

        private bool _authFailureReported;

        private int _consecutiveFailures;

        private long _dropped;

        private Task? _loop;

        private CancellationTokenSource? _loopCancel;

        /// <summary>
        /// Creates a shipper with its own HttpClient, disposed by <see cref="Dispose"/>.
        /// </summary>
        /// <param name="options">The settings; validated here.</param>
        public ApiLogShipper(ApiLogShipperOptions options)
            : this(options, new HttpClient(), true, new LogStoreThrottle(), line => Console.Error.WriteLine(line))
        {
        }

        /// <summary>
        /// Creates a shipper that sends through the given HttpClient (owned by the caller, created once).
        /// </summary>
        /// <param name="options">The settings; validated here.</param>
        /// <param name="httpClient">The client to post with; it must not carry its own retry handler.</param>
        public ApiLogShipper(ApiLogShipperOptions options, HttpClient httpClient)
            : this(options, httpClient, false, new LogStoreThrottle(), line => Console.Error.WriteLine(line))
        {
        }

        /// <summary>Test seam: inject the throttle clock and the local report writer.</summary>
        /// <param name="options">The settings; validated here and used to build the ingest URL.</param>
        /// <param name="httpClient">The client to post with.</param>
        /// <param name="ownsHttpClient">True when <see cref="Dispose"/> must also dispose <paramref name="httpClient"/>.</param>
        /// <param name="throttle">Suppresses repeated messages before they are queued.</param>
        /// <param name="report">Receives the shipper's own fault and status lines.</param>
        internal ApiLogShipper(ApiLogShipperOptions options, HttpClient httpClient, bool ownsHttpClient, LogStoreThrottle throttle, Action<string> report)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            options.Validate();
            _options = options;
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _ownsHttpClient = ownsHttpClient;
            _throttle = throttle ?? throw new ArgumentNullException(nameof(throttle));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            UriBuilder endpointBuilder = new UriBuilder(new Uri(options.BaseUrl, UriKind.Absolute));
            string basePath = endpointBuilder.Path.TrimEnd(Path.AltDirectorySeparatorChar);
            endpointBuilder.Path = basePath + Path.AltDirectorySeparatorChar + Route;
            _endpoint = endpointBuilder.Uri;
        }

        /// <summary>Entries waiting to be sent.</summary>
        public int queuedCount
        {
            get
            {
                lock (_gate)
                {
                    return _queue.Count;
                }
            }
        }

        /// <summary>Failed POSTs in a row (reset by a sent or dropped batch).</summary>
        internal int consecutiveFailures => Volatile.Read(ref _consecutiveFailures);

        /// <summary>Unsubscribes, cancels the loop and disposes the HttpClient when this shipper created it.</summary>
        public void Dispose()
        {
            LogMessage.LogAdded -= OnLogAdded;
            if (_loopCancel != null)
            {
                _loopCancel.Cancel();
                _loopCancel.Dispose();
            }
            if (_ownsHttpClient)
            {
                _httpClient.Dispose();
            }
        }

        /// <summary>
        /// Subscribes to <see cref="LogMessage.LogAdded"/> and starts the background send loop.
        /// </summary>
        /// <param name="cancellationToken">Stops the loop when cancelled (call <see cref="StopAsync"/> to also flush).</param>
        /// <exception cref="InvalidOperationException">The shipper was already started.</exception>
        public void Start(CancellationToken cancellationToken)
        {
            if (_loop != null)
            {
                throw new InvalidOperationException("ApiLogShipper.Start was already called.");
            }
            _loopCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            LogMessage.LogAdded += OnLogAdded;
            CancellationToken token = _loopCancel.Token;
            _loop = Task.Run(() => RunAsync(token), CancellationToken.None);
        }

        /// <summary>
        /// Stops the loop, unsubscribes, then sends what is left (including throttle summaries) within
        /// <paramref name="finalFlushTimeout"/>. Entries still waiting after it are reported on standard error.
        /// </summary>
        /// <param name="finalFlushTimeout">The time budget for the final flush; must be positive.</param>
        public async Task StopAsync(TimeSpan finalFlushTimeout)
        {
            if (finalFlushTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(finalFlushTimeout), finalFlushTimeout, "The final flush timeout must be positive.");
            }
            LogMessage.LogAdded -= OnLogAdded;
            using (CancellationTokenSource budget = new CancellationTokenSource(finalFlushTimeout))
            {
                if (_loopCancel != null && _loop != null)
                {
#if NET8_0_OR_GREATER
                    await _loopCancel.CancelAsync().ConfigureAwait(false);
#else
                    _loopCancel.Cancel();
#endif
                    Task stopped = await Task.WhenAny(_loop, Task.Delay(Timeout.Infinite, budget.Token)).ConfigureAwait(false);
                    if (!ReferenceEquals(stopped, _loop))
                    {
                        int left = queuedCount;
                        _report(ReportPrefix + "Warning: the send loop did not stop within " + finalFlushTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s; stopped with " + left + " log entries not sent.");
                        return;
                    }
                    await _loop.ConfigureAwait(false);
                }
                await FinalFlushAsync(budget.Token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Queues one message: skips Debug, Trace, empty text and anything raised on the shipping flow, applies the
        /// throttle, appends and drops the oldest beyond capacity. Never blocks beyond a short lock and never throws.
        /// </summary>
        /// <param name="log">The message that was just raised.</param>
        internal void Accept(LogMessage log)
        {
            string? logged = log.Message;
            if (ShippingFlow.Value || log.messageType == MessageType.Debug || log.messageType == MessageType.Trace)
            {
                return;
            }
            if (logged == null || logged.Length == 0)
            {
                return;
            }
            string message = logged;
            string category = log.Category == null ? string.Empty : log.Category;
            if (!_throttle.TryPass(category, log.messageType, null, message))
            {
                return;
            }
            if (log.Properties != null)
            {
                message = message + " " + log.Properties;
            }
            DateTime at = DateTime.SpecifyKind(log.timeStamp, DateTimeKind.Utc);
            Append(new ShippedEntry(log.messageType.ToString(), message, OperationOf(log), at), front: false);
        }

        /// <summary>
        /// Sends one batch and returns what happened. Used by the loop and the final flush.
        /// </summary>
        /// <param name="cancellationToken">Cancels the POST; the batch is put back in the queue before the cancellation is rethrown.</param>
        /// <returns>Whether there was nothing to send, or the batch was accepted, dropped or queued again.</returns>
        internal async Task<FlushOutcome> FlushOnceAsync(CancellationToken cancellationToken)
        {
            AppendSummaries(force: false);
            List<ShippedEntry> batch = TakeBatch();
            if (batch.Count == 0)
            {
                return FlushOutcome.Empty;
            }
            string body = BuildBody(batch);
            (HttpStatusCode? status, FlushOutcome? outcome) = await PostBatchAsync(batch, body, cancellationToken).ConfigureAwait(false);
            if (outcome.HasValue)
            {
                return outcome.Value;
            }
            return HandleAnswer(status!.Value, batch, body);
        }

        /// <summary>
        /// Writes a fault of the shipper itself to the local report (standard error), never into <see cref="LogMessage"/>,
        /// which would feed the shipper its own failures. Listed in aa0005.logger_methods.
        /// </summary>
        /// <param name="text">What was happening, including the severity word.</param>
        /// <param name="exception">The fault; written in full.</param>
        internal void LogFault(string text, Exception exception)
        {
            _report(ReportPrefix + text + ": " + exception);
        }

        /// <summary>The wait before the next retry after the current run of failures.</summary>
        /// <returns>The flush interval when nothing has failed; otherwise the doubling backoff, capped at the maximum.</returns>
        internal TimeSpan NextRetryDelay()
        {
            int failures = consecutiveFailures;
            if (failures <= 0)
            {
                return _options.flushInterval;
            }
            double ticks = _options.backoffBase.Ticks * Math.Pow(2, Math.Min(failures - 1, 30));
            return ticks >= _options.backoffMax.Ticks ? _options.backoffMax : TimeSpan.FromTicks((long)ticks);
        }

        /// <summary>Adds one entry to the queue, trims it to capacity and wakes the send loop when a full batch waits.</summary>
        /// <param name="entry">The entry to queue.</param>
        /// <param name="front">True to put it before everything already waiting.</param>
        private void Append(ShippedEntry entry, bool front)
        {
            lock (_gate)
            {
                if (front)
                {
                    _queue.AddFirst(entry);
                }
                else
                {
                    _queue.AddLast(entry);
                }
                TrimLocked();
                SignalLocked();
            }
        }

        /// <summary>Queues one Warning for each throttle summary that is ready.</summary>
        /// <param name="force">True to also summarize keys whose window is still open.</param>
        private void AppendSummaries(bool force)
        {
            foreach (LogStoreThrottleSummary summary in _throttle.TakeSummaries(force))
            {
                Append(new ShippedEntry(MessageType.Warning.ToString(), summary.Text, nameof(LogStoreThrottle), DateTime.UtcNow), front: false);
            }
        }

        /// <summary>Redacts, clips and serializes a batch into the ingest request JSON.</summary>
        /// <param name="batch">The entries to send.</param>
        /// <returns>The JSON body.</returns>
        private string BuildBody(List<ShippedEntry> batch)
        {
            List<WireLine> lines = new List<WireLine>(batch.Count);
            foreach (ShippedEntry entry in batch)
            {
                lines.Add(new WireLine
                {
                    Level = entry.Level,
                    Message = Clip(RedactText(entry.Message)),
                    Operation = entry.Operation,
                    Timestamp = entry.at.ToString("O", CultureInfo.InvariantCulture),
                });
            }
            return JsonSerializer.Serialize(new WireBody { Logs = lines });
        }

        /// <summary>Cuts text to the longest message the API accepts.</summary>
        /// <param name="text">The message text.</param>
        /// <returns>The text, truncated to <see cref="ApiLogShipperOptions.MaxMessageLength"/> characters when longer.</returns>
        private static string Clip(string text)
        {
            return text.Length <= ApiLogShipperOptions.MaxMessageLength ? text : text.Substring(0, ApiLogShipperOptions.MaxMessageLength);
        }

        /// <summary>
        /// Sends the queue and every pending throttle summary until it is empty, a send must be retried or the time runs out,
        /// then reports how many entries are left.
        /// </summary>
        /// <param name="budget">Cancelled when the final flush time is used up.</param>
        private async Task FinalFlushAsync(CancellationToken budget)
        {
            ShippingFlow.Value = true;
            foreach (LogStoreThrottleSummary summary in _throttle.TakeSummaries(force: true))
            {
                Append(new ShippedEntry(MessageType.Warning.ToString(), summary.Text, nameof(LogStoreThrottle), DateTime.UtcNow), front: false);
            }
            try
            {
                while (true)
                {
                    FlushOutcome outcome = await FlushOnceAsync(budget).ConfigureAwait(false);
                    if (outcome == FlushOutcome.Empty || outcome == FlushOutcome.Retry)
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException exception) when (budget.IsCancellationRequested)
            {
                LogFault("Warning: the final flush ran out of time", exception);
            }
            int left = queuedCount;
            if (left > 0)
            {
                _report(ReportPrefix + "Warning: stopped with " + left + " log entries not sent.");
            }
        }

        /// <summary>Decides from the HTTP status whether the batch is done, dropped or retried.</summary>
        /// <param name="status">The status the ingest answered with.</param>
        /// <param name="batch">The entries that were posted.</param>
        /// <param name="body">The JSON that was posted.</param>
        /// <returns>The outcome of this flush.</returns>
        private FlushOutcome HandleAnswer(HttpStatusCode status, List<ShippedEntry> batch, string body)
        {
            int code = (int)status;
            if (code >= 200 && code <= 299)
            {
                return HandleSent();
            }
            if (code == 401 || code == 403)
            {
                return HandleUnauthorized(batch, code);
            }
            if (IsRetryStatus(code))
            {
                return Retry(batch, "Warning: " + _endpoint + " answered " + code + " for " + batch.Count + " log entries");
            }
            return HandleRejected(code, batch, body);
        }

        /// <summary>Drops a batch the API refused for good and reports it with a preview of the body.</summary>
        /// <param name="code">The HTTP status code.</param>
        /// <param name="batch">The entries being dropped.</param>
        /// <param name="body">The JSON that was posted.</param>
        /// <returns><see cref="FlushOutcome.Discarded"/>.</returns>
        private FlushOutcome HandleRejected(int code, List<ShippedEntry> batch, string body)
        {
            Interlocked.Exchange(ref _consecutiveFailures, 0);
            string preview = body.Length <= MaxRejectedBatchPreviewLength
                ? body
                : body.Substring(0, MaxRejectedBatchPreviewLength) + "... (" + body.Length.ToString(CultureInfo.InvariantCulture) + " chars total)";
            _report(ReportPrefix + "Error: " + _endpoint + " answered " + code + " and rejected a batch of " + batch.Count + " log entries; the batch is dropped. Batch preview: " + preview);
            return FlushOutcome.Discarded;
        }

        /// <summary>Resets the failure state after a successful POST and queues a Warning for entries dropped while the queue was full.</summary>
        /// <returns><see cref="FlushOutcome.Sent"/>.</returns>
        private FlushOutcome HandleSent()
        {
            Interlocked.Exchange(ref _consecutiveFailures, 0);
            _authFailureReported = false;
            long dropped = Interlocked.Exchange(ref _dropped, 0);
            if (dropped > 0)
            {
                Append(new ShippedEntry(MessageType.Warning.ToString(), "ApiLogShipper dropped " + dropped + " log entries because its queue (capacity " + _options.capacity + ") was full while the API could not be reached.", nameof(ApiLogShipper), DateTime.UtcNow), front: true);
            }
            return FlushOutcome.Sent;
        }

        /// <summary>Keeps the batch queued after a 401 or 403, forces the longest backoff and reports the bad key once.</summary>
        /// <param name="batch">The entries that were refused.</param>
        /// <param name="code">The HTTP status code.</param>
        /// <returns><see cref="FlushOutcome.Retry"/>.</returns>
        private FlushOutcome HandleUnauthorized(List<ShippedEntry> batch, int code)
        {
            ReturnToFront(batch);
            Interlocked.Exchange(ref _consecutiveFailures, int.MaxValue / 2);
            if (!_authFailureReported)
            {
                _authFailureReported = true;
                _report(ReportPrefix + "Critical: " + _endpoint + " answered " + code + ": the client API key is missing the logs:write scope or is not valid. Logs stay queued and the shipper retries every " + _options.backoffMax.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s.");
            }
            return FlushOutcome.Retry;
        }

        /// <summary>Says whether a status is worth sending the same batch again: 408, 429 and server errors.</summary>
        /// <param name="code">The HTTP status code.</param>
        /// <returns>True when the batch should be retried.</returns>
        private static bool IsRetryStatus(int code)
        {
            return code == 408 || code == 429 || code >= 500;
        }

        /// <summary>Handles <see cref="LogMessage.LogAdded"/> by queueing the message.</summary>
        /// <param name="sender">The raiser of the event.</param>
        /// <param name="e">Carries the new message.</param>
        private void OnLogAdded(object sender, LogMessageEventArgs e)
        {
            Accept(e.Log);
        }

        /// <summary>Picks the operation name to send: a scoped operation property first, else the message's operation name.</summary>
        /// <param name="log">The message being shipped.</param>
        /// <returns>The operation name, or an empty string when the message has none.</returns>
        private static string OperationOf(LogMessage log)
        {
            if (log.StructuredProperties != null
                && log.StructuredProperties.TryGetValue(LogMessage.OperationPropertyKey, out object? scoped)
                && scoped != null)
            {
                return Convert.ToString(scoped, CultureInfo.InvariantCulture)!;
            }
            // Factories always set LocalOperationName; a message built by hand may have none, sent as empty.
            return log.LocalOperationName == null ? string.Empty : log.LocalOperationName;
        }

        /// <summary>Posts one batch within the POST timeout; a network error or timeout puts the batch back in the queue.</summary>
        /// <param name="batch">The entries in the body, re-queued on failure.</param>
        /// <param name="body">The JSON to post.</param>
        /// <param name="cancellationToken">Cancels the POST.</param>
        /// <returns>The status when the server answered; otherwise the outcome of the failed attempt.</returns>
        private async Task<(HttpStatusCode? Status, FlushOutcome? Outcome)> PostBatchAsync(List<ShippedEntry> batch, string body, CancellationToken cancellationToken)
        {
            try
            {
                using (CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _endpoint))
                {
                    limit.CancelAfter(_options.postTimeout);
                    request.Headers.Add(ApiKeyHeader, _options.ClientApiKey);
                    request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    using (HttpResponseMessage response = await _httpClient.SendAsync(request, limit.Token).ConfigureAwait(false))
                    {
                        return (response.StatusCode, null);
                    }
                }
            }
            catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
            {
                ReturnToFront(batch);
                LogFault("Warning: stopping during a POST of " + batch.Count + " log entries; they stay queued", exception);
                throw;
            }
            catch (Exception exception) when (exception is HttpRequestException || exception is OperationCanceledException)
            {
                string reason = exception is OperationCanceledException
                    ? "timed out after " + _options.postTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s"
                    : exception.GetType().Name;
                FlushOutcome outcome = RequeueForRetry(batch);
                LogFault("Warning: POST of " + batch.Count + " log entries to " + _endpoint + " failed (" + reason + "); the entries stay queued and the next try is in " + NextRetryDelay().TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s", exception);
                return (null, outcome);
            }
        }

        /// <summary>Applies the configured redactor; if it throws, the whole message is withheld.</summary>
        /// <param name="text">The message text.</param>
        /// <returns>The text that is safe to send.</returns>
        private string RedactText(string text)
        {
            Func<string, string>? redact = _options.Redact;
            if (redact == null)
            {
                return text;
            }
            try
            {
                return redact(text);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Never send text the redactor could not clean: replace it and report the fault locally.
                LogFault("Error: the Redact function threw; the message was replaced", exception);
                return "[message withheld: redaction failed with " + exception.GetType().Name + "]";
            }
        }

        /// <summary>Puts a batch back in front and counts one more failure in a row.</summary>
        /// <param name="batch">The entries that were not sent.</param>
        /// <returns><see cref="FlushOutcome.Retry"/>.</returns>
        private FlushOutcome RequeueForRetry(List<ShippedEntry> batch)
        {
            ReturnToFront(batch);
            Interlocked.Increment(ref _consecutiveFailures);
            return FlushOutcome.Retry;
        }

        /// <summary>Re-queues a batch after a retryable answer and reports when the next try is.</summary>
        /// <param name="batch">The entries that were not sent.</param>
        /// <param name="report">The start of the report line, saying what happened.</param>
        /// <returns><see cref="FlushOutcome.Retry"/>.</returns>
        private FlushOutcome Retry(List<ShippedEntry> batch, string report)
        {
            RequeueForRetry(batch);
            _report(ReportPrefix + report + "; the entries stay queued and the next try is in " + NextRetryDelay().TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s.");
            return FlushOutcome.Retry;
        }

        /// <summary>Puts a batch back at the head of the queue in its original order, then trims to capacity.</summary>
        /// <param name="batch">The entries to restore.</param>
        private void ReturnToFront(List<ShippedEntry> batch)
        {
            lock (_gate)
            {
                for (int index = batch.Count - 1; index >= 0; index--)
                {
                    _queue.AddFirst(batch[index]);
                }
                TrimLocked();
            }
        }

        /// <summary>The background loop: sends batches, waits for the flush interval or a full batch, and backs off after failures.</summary>
        /// <param name="cancellationToken">Ends the loop.</param>
        private async Task RunAsync(CancellationToken cancellationToken)
        {
            ShippingFlow.Value = true;
            bool faulted = false;
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    if (faulted)
                    {
                        faulted = false;
                        await Task.Delay(_options.backoffMax, cancellationToken).ConfigureAwait(false);
                    }
                    // A POST already in flight is never cancelled by stopping: the server may have accepted it,
                    // and resending it from the final flush would duplicate entries. The POST timeout still applies.
                    FlushOutcome outcome = await FlushOnceAsync(CancellationToken.None).ConfigureAwait(false);
                    if (outcome == FlushOutcome.Retry)
                    {
                        await Task.Delay(NextRetryDelay(), cancellationToken).ConfigureAwait(false);
                    }
                    else if (queuedCount < _options.batchSize)
                    {
                        await _batchReady.WaitAsync(_options.flushInterval, cancellationToken).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
                {
                    LogFault("Warning: send loop stopped with " + queuedCount + " log entries queued", exception);
                    return;
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    // Unexpected fault (for example a redactor bug): report it and keep shipping after a backoff wait.
                    LogFault("Error: the send loop failed and continues after " + _options.backoffMax.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s", exception);
                    faulted = true;
                }
            }
        }

        /// <summary>Wakes the send loop when a full batch is waiting. The caller holds the queue lock.</summary>
        private void SignalLocked()
        {
            if (_queue.Count >= _options.batchSize && _batchReady.CurrentCount == 0)
            {
                _batchReady.Release();
            }
        }

        /// <summary>Removes up to one batch of the oldest entries from the queue.</summary>
        /// <returns>The entries, empty when nothing is waiting.</returns>
        private List<ShippedEntry> TakeBatch()
        {
            lock (_gate)
            {
                List<ShippedEntry> batch = new List<ShippedEntry>(Math.Min(_options.batchSize, _queue.Count));
                while (batch.Count < _options.batchSize && _queue.First != null)
                {
                    batch.Add(_queue.First.Value);
                    _queue.RemoveFirst();
                }
                return batch;
            }
        }

        /// <summary>Drops and counts the oldest entries beyond capacity. The caller holds the queue lock.</summary>
        private void TrimLocked()
        {
            while (_queue.Count > _options.capacity)
            {
                _queue.RemoveFirst();
                Interlocked.Increment(ref _dropped);
            }
        }

        /// <summary>What one flush did.</summary>
        internal enum FlushOutcome
        {
            /// <summary>Nothing was waiting.</summary>
            Empty = 0,
            /// <summary>The API accepted the batch.</summary>
            Sent = 1,
            /// <summary>The API rejected the batch for good; it was dropped.</summary>
            Discarded = 2,
            /// <summary>The batch went back in front; wait <see cref="NextRetryDelay"/> and try again.</summary>
            Retry = 3,
        }

        /// <summary>One queued log entry, already reduced to the values the ingest takes.</summary>
        private sealed class ShippedEntry
        {
            /// <summary>Creates a queued entry.</summary>
            /// <param name="level">The message type name.</param>
            /// <param name="message">The message text, not yet redacted or clipped.</param>
            /// <param name="operation">The operation that logged it.</param>
            /// <param name="at">The UTC time it was logged.</param>
            internal ShippedEntry(string level, string message, string operation, DateTime at)
            {
                Level = level;
                Message = message;
                Operation = operation;
                this.at = at;
            }

            /// <summary>The UTC time the entry was logged.</summary>
            internal DateTime at { get; }

            /// <summary>The message type name sent as the level.</summary>
            internal string Level { get; }

            /// <summary>The message text before redaction and clipping.</summary>
            internal string Message { get; }

            /// <summary>The operation that logged the entry.</summary>
            internal string Operation { get; }
        }

        /// <summary>The JSON body of one ingest request.</summary>
        private sealed class WireBody
        {
            /// <summary>The entries of the request.</summary>
            [JsonPropertyName("logs")]
            public List<WireLine> Logs { get; set; } = new List<WireLine>();
        }

        /// <summary>One entry as the ingest reads it.</summary>
        private sealed class WireLine
        {
            /// <summary>The message type name.</summary>
            [JsonPropertyName("level")]
            public string Level { get; set; } = string.Empty;

            /// <summary>The redacted and clipped message text.</summary>
            [JsonPropertyName("message")]
            public string Message { get; set; } = string.Empty;

            /// <summary>The operation that logged the entry.</summary>
            [JsonPropertyName("operation")]
            public string Operation { get; set; } = string.Empty;

            /// <summary>The UTC log time in round-trip ("O") format.</summary>
            [JsonPropertyName("timestamp")]
            public string Timestamp { get; set; } = string.Empty;
        }
    }
}
