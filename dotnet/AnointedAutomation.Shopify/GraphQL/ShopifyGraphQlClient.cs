// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Transport-neutral Shopify Admin GraphQL client over a caller-supplied HttpClient. Builds the graphql.json POST with
// X-Shopify-Access-Token, paces on the shop's cost bucket, retries 429 / THROTTLED / 5xx / network failures under
// ShopifyRetryPolicy (never resending an unkeyed mutation after an unknown outcome) and returns the raw envelope.
// Every failure is logged with the operation name, status and a short reason; never the token or the full body.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>Shopify Admin GraphQL client for one store.</summary>
    public sealed class ShopifyGraphQlClient
    {
        /// <summary>Header carrying the Admin API access token.</summary>
        public const string AccessTokenHeader = "X-Shopify-Access-Token";

        /// <summary>Longest body snippet put in a log line.</summary>
        public const int LogSnippetLength = 200;

        private readonly HttpClient _http;
        private readonly ShopifyGraphQlClientOptions _options;
        private readonly IShopifyStoreContext _store;

        /// <summary>Create a client with <see cref="ShopifyGraphQlClientOptions.Standard"/> and a private cost bucket.</summary>
        public ShopifyGraphQlClient(HttpClient http, IShopifyStoreContext store)
            : this(http, store, ShopifyGraphQlClientOptions.Standard(new ShopifyCostBucket()))
        {
        }

        /// <summary>Create a client. Every argument and option is required.</summary>
        public ShopifyGraphQlClient(HttpClient http, IShopifyStoreContext store, ShopifyGraphQlClientOptions options)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (options.RetryPolicy == null || options.CostBucket == null || options.Scheduler == null
                || options.Delay == null || options.Clock == null)
            {
                throw new ArgumentException("Every ShopifyGraphQlClientOptions property is required.", nameof(options));
            }
            if (options.MaxPreThrottleWait < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxPreThrottleWait must not be negative.");
            }
        }

        /// <summary>
        /// Run a mutation and return data.&lt;<paramref name="mutationField"/>&gt;. Throws
        /// <see cref="ShopifyGraphQlException"/> (Failed) on top-level errors, userErrors, or a missing payload.
        /// </summary>
        public async Task<JsonElement> MutateAsync(ShopifyGraphQlRequest request, string mutationField, CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (string.IsNullOrWhiteSpace(mutationField))
            {
                throw new ArgumentException("A mutation field is required.", nameof(mutationField));
            }
            ShopifyGraphQlResponse response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            string? error = ShopifyGraphQlErrors.FirstMutationError(response.Root, mutationField);
            if (error != null)
            {
                LogEvent(ShopifyGraphQlLogKind.MutationNotApplied, MessageType.Error, request.OperationName, response.StatusCode,
                    $"Shopify GraphQL mutation {request.OperationName} ({mutationField}) did not apply (HTTP {response.StatusCode}): {error}", null, null);
                throw new ShopifyGraphQlException(request.OperationName, response.StatusCode, ShopifyCallOutcome.Failed, error, null);
            }
            ShopifyGraphQlErrors.TryGetPayload(response.Root, mutationField, out JsonElement payload);
            return payload;
        }

        /// <summary>
        /// <see cref="SendAsync"/>, then throw <see cref="ShopifyGraphQlException"/> when the answer carries top-level
        /// errors and no data. A partial answer (errors plus data) is logged at Warning and returned.
        /// </summary>
        public async Task<ShopifyGraphQlResponse> QueryAsync(ShopifyGraphQlRequest request, CancellationToken cancellationToken)
        {
            ShopifyGraphQlResponse response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            string? errors = response.ErrorSummary;
            if (errors == null)
            {
                return response;
            }
            if (response.HasData)
            {
                LogEvent(ShopifyGraphQlLogKind.PartialData, MessageType.Warning, request.OperationName, response.StatusCode,
                    $"Shopify GraphQL {request.OperationName} returned partial data with errors: {errors}", null, null);
                return response;
            }
            LogEvent(ShopifyGraphQlLogKind.QueryFailed, MessageType.Error, request.OperationName, response.StatusCode,
                $"Shopify GraphQL {request.OperationName} failed (HTTP {response.StatusCode}): {errors}", null, null);
            throw new ShopifyGraphQlException(request.OperationName, response.StatusCode, ShopifyCallOutcome.Failed, errors, null);
        }

        /// <summary>
        /// Send with pacing and retries and return the envelope of the final 2xx answer (which may still carry
        /// top-level errors other than THROTTLED). Throws <see cref="ShopifyGraphQlException"/> on a non-retryable
        /// status, exhausted retries, a non-JSON body, <see cref="ShopifyCallOutcome.Indeterminate"/> for a mutation that
        /// met a 5xx or network failure and was not resent, or <see cref="ShopifyCallOutcome.NotSent"/> when
        /// <see cref="ShopifyGraphQlRequest.MaxPreSendWait"/> stopped the send. The exception carries no body; callers that
        /// need the status and body of every final answer use <see cref="SendFinalAsync"/>. Cancellation of
        /// <paramref name="cancellationToken"/> is rethrown.
        /// </summary>
        public async Task<ShopifyGraphQlResponse> SendAsync(ShopifyGraphQlRequest request, CancellationToken cancellationToken)
        {
            ShopifyGraphQlFinalResult result = await SendFinalAsync(request, cancellationToken).ConfigureAwait(false);
            if (result.Outcome == ShopifyCallOutcome.Answered)
            {
                if (result.Response == null)
                {
                    throw new InvalidOperationException("An answered Shopify GraphQL call carries a parsed response.");
                }
                return result.Response;
            }
            if (result.Outcome == ShopifyCallOutcome.NotSent)
            {
                if (!result.RetryNotBefore.HasValue)
                {
                    throw new InvalidOperationException("A not-sent Shopify GraphQL call carries a retry time.");
                }
                throw new ShopifyGraphQlException(request.OperationName, result.StatusCode, result.Outcome, result.Reason,
                    result.Error, result.RetryNotBefore.Value);
            }
            throw new ShopifyGraphQlException(request.OperationName, result.StatusCode, result.Outcome, result.Reason, result.Error);
        }

        /// <summary>
        /// Send with pacing and retries and return how the call ended instead of throwing, for ANY final answer: the last
        /// HTTP status and raw body (4xx and 5xx included), the parsed envelope when the body is JSON, and the outcome
        /// (<see cref="ShopifyCallOutcome.Answered"/>, <see cref="ShopifyCallOutcome.Failed"/>,
        /// <see cref="ShopifyCallOutcome.Indeterminate"/> or <see cref="ShopifyCallOutcome.NotSent"/>). Pacing, retries,
        /// the resend veto and logging are exactly those of <see cref="SendAsync"/>. Still throws for a caller mistake
        /// (null request, invalid store values) and rethrows cancellation of <paramref name="cancellationToken"/>.
        /// </summary>
        public async Task<ShopifyGraphQlFinalResult> SendFinalAsync(ShopifyGraphQlRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            string url = ShopifyEndpoints.Graphql(_store.ShopDomain, _store.ApiVersion);
            int attempt = 0;
            int sends = 0;
            int throttledRounds = 0;
            int lastStatus = 0;
            string? lastBody = null;
            ShopifyGraphQlResponse? lastResponse = null;
            bool lastThrottled = false;
            bool unknownOutcome = false;
            while (true)
            {
                attempt++;
                (double reserved, TimeSpan preWait, ShopifyGraphQlFinalResult? stopped) = Reserve(
                    request, (lastStatus, lastBody, lastResponse, lastThrottled), sends, unknownOutcome);
                if (stopped != null)
                {
                    return stopped;
                }
                Attempt result = await ScheduleAsync(url, request, reserved, preWait, cancellationToken).ConfigureAwait(false);
                sends++;

                ShopifyRetryDecision decision;
                ShopifyResendReason resendReason;
                bool throttled = false;
                if (result.NetworkError != null)
                {
                    decision = _options.RetryPolicy.OnNetworkFailure(request, attempt);
                    resendReason = ShopifyResendReason.UnknownOutcome;
                    lastStatus = 0;
                    lastBody = null;
                    lastResponse = null;
                }
                else
                {
                    lastStatus = result.Status;
                    lastBody = result.Body;
                    lastResponse = result.Response;
                    (ShopifyQueryCost? cost, bool isThrottled) = ObserveAnswer(request, result);
                    throttled = isThrottled;
                    if (IsSuccess(result.Status) && result.Response == null)
                    {
                        Exception? notJson = result.ParseError;
                        string snippet = Snippet(result.Body);
                        LogEvent(ShopifyGraphQlLogKind.NonJsonAnswer, MessageType.Error, request.OperationName, result.Status,
                            $"Shopify GraphQL {request.OperationName} returned HTTP {result.Status} with a non-JSON body: {snippet}", snippet, notJson);
                        return new ShopifyGraphQlFinalResult(ShopifyCallOutcome.Failed, (result.Status, result.Body, null),
                            "non-JSON body", false, notJson, sends, null);
                    }
                    decision = _options.RetryPolicy.OnResponse(request, result.Status, throttled, cost, result.RetryAfter,
                        (attempt, throttledRounds), _options.Clock.GetUtcNow());
                    resendReason = ReasonForRetry(result.Status, throttled);
                }
                lastThrottled = throttled;

                decision = ApplyGuard(request, decision, resendReason);
                if (throttled)
                {
                    throttledRounds++;
                    attempt--; // THROTTLED rounds are counted on their own budget.
                }

                if (decision.Action != ShopifyRetryAction.Retry)
                {
                    return Finish(request, result, decision, lastStatus, throttled, sends);
                }
                unknownOutcome |= resendReason == ShopifyResendReason.UnknownOutcome;
                await WaitForRetryAsync(request, result, decision, lastStatus, cancellationToken).ConfigureAwait(false);
            }
        }

        internal static string Snippet(string? body)
        {
            if (string.IsNullOrEmpty(body))
            {
                return string.Empty;
            }
            return body.Length <= LogSnippetLength ? body : body.Substring(0, LogSnippetLength) + "...";
        }

        private ShopifyRetryDecision ApplyGuard(ShopifyGraphQlRequest request, ShopifyRetryDecision decision, ShopifyResendReason resendReason)
        {
            if (decision.Action == ShopifyRetryAction.Retry && _options.ResendGuard != null
                && !_options.ResendGuard.MayResend(request, resendReason))
            {
                decision = resendReason == ShopifyResendReason.UnknownOutcome && request.IsMutation
                    ? new ShopifyRetryDecision(ShopifyRetryAction.StopIndeterminate, TimeSpan.Zero,
                        decision.Reason + " on a mutation whose resend the caller vetoed; outcome unknown, not resent")
                    : new ShopifyRetryDecision(ShopifyRetryAction.GiveUp, TimeSpan.Zero,
                        decision.Reason + " and the caller vetoed the resend");
            }
            return decision;
        }

        private ShopifyGraphQlFinalResult Finish(ShopifyGraphQlRequest request, Attempt result, ShopifyRetryDecision decision, int lastStatus, bool throttled, int sends)
        {
            switch (decision.Action)
            {
                case ShopifyRetryAction.Accept:
                    if (result.Response == null)
                    {
                        throw new ShopifyGraphQlException(request.OperationName, result.Status,
                            ShopifyCallOutcome.Failed, "accepted answer without a parsed body", null);
                    }
                    return new ShopifyGraphQlFinalResult(ShopifyCallOutcome.Answered, (result.Status, result.Body, result.Response),
                        null, false, null, sends, null);
                case ShopifyRetryAction.StopIndeterminate:
                    string indeterminateSnippet = Snippet(result.Body);
                    LogEvent(ShopifyGraphQlLogKind.IndeterminateOutcome, MessageType.Critical, request.OperationName, lastStatus,
                        $"Shopify GraphQL {request.OperationName} outcome UNKNOWN: {decision.Reason} (HTTP {lastStatus}); not resent, reconcile before acting again. Body: {indeterminateSnippet}",
                        indeterminateSnippet, result.NetworkError);
                    return new ShopifyGraphQlFinalResult(ShopifyCallOutcome.Indeterminate, (lastStatus, result.Body, result.Response),
                        decision.Reason, throttled, result.NetworkError, sends, null);
                default:
                    string? reason = result.Response != null && result.Response.ErrorSummary != null
                        ? decision.Reason + ": " + result.Response.ErrorSummary
                        : decision.Reason;
                    string gaveUpSnippet = Snippet(result.Body);
                    LogEvent(ShopifyGraphQlLogKind.GaveUp, MessageType.Error, request.OperationName, lastStatus,
                        $"Shopify GraphQL {request.OperationName} gave up: {reason} (HTTP {lastStatus}). Body: {gaveUpSnippet}",
                        gaveUpSnippet, result.NetworkError);
                    return new ShopifyGraphQlFinalResult(ShopifyCallOutcome.Failed, (lastStatus, result.Body, result.Response),
                        reason, throttled, result.NetworkError, sends, null);
            }
        }

        private static bool IsSuccess(int status)
        {
            return status >= 200 && status < 300;
        }

        /// <summary>Hand one row to the consumer's sink, or log it through AnointedAutomation.Logging when none is set.</summary>
        private void LogEvent(ShopifyGraphQlLogKind kind, MessageType level, string operation, int status, string message,
            string? bodySnippet, Exception? exception)
        {
            if (_options.LogSink != null)
            {
                _options.LogSink.Write(new ShopifyGraphQlLogEvent(kind, level, operation, status, message, bodySnippet, exception));
                return;
            }
            switch (level)
            {
                case MessageType.Warning:
                    LogMessage.Warning(message, exception);
                    break;
                case MessageType.Error:
                    LogMessage.Error(message, exception);
                    break;
                case MessageType.Critical:
                    LogMessage.Critical(message, exception);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, "The client logs at Warning, Error or Critical.");
            }
        }

        private void LogNonJsonBody(string operation, int status, string snippet, JsonException ex)
        {
            string message = $"Shopify GraphQL {operation} HTTP {status} body is not JSON: {snippet}";
            if (_options.LogSink != null)
            {
                _options.LogSink.Write(new ShopifyGraphQlLogEvent(ShopifyGraphQlLogKind.NonJsonBody, MessageType.Warning, operation, status, message, snippet, ex));
                return;
            }
            LogMessage.Warning(message, ex, ("operation", operation), ("httpStatus", status));
        }

        private (ShopifyQueryCost? Cost, bool Throttled) ObserveAnswer(ShopifyGraphQlRequest request, Attempt result)
        {
            ShopifyQueryCost? cost = result.Response == null ? null : result.Response.Cost;
            bool bodyThrottled = result.Response != null && ShopifyGraphQlErrors.IsThrottled(result.Response.Root);
            _options.CostBucket.Observe(request.Query, cost, bodyThrottled, _options.Clock.GetUtcNow());
            // Only a 2xx THROTTLED answer uses the throttled-round budget; any other status (a 429 or 5xx whose
            // body also says THROTTLED) counts against the attempt budget, so the loop always terminates.
            bool throttled = bodyThrottled && IsSuccess(result.Status);
            return (cost, throttled);
        }

        private static ShopifyResendReason ReasonForRetry(int status, bool throttled)
        {
            if (status == 429)
            {
                return ShopifyResendReason.RateLimited;
            }
            else if (throttled)
            {
                return ShopifyResendReason.Throttled;
            }
            else
            {
                return ShopifyResendReason.UnknownOutcome;
            }
        }

        private (double Cost, TimeSpan Wait, ShopifyGraphQlFinalResult? Stopped) Reserve(
            ShopifyGraphQlRequest request, (int Status, string? Body, ShopifyGraphQlResponse? Response, bool Throttled) last,
            int sends, bool unknownOutcome)
        {
            double reserved = _options.CostBucket.EstimateCost(request.Query);
            DateTimeOffset reservedAt = _options.Clock.GetUtcNow();
            TimeSpan preWait;
            if (request.MaxPreSendWait.HasValue)
            {
                DateTimeOffset notBefore;
                if (!_options.CostBucket.TryReserve(reserved, reservedAt, request.Priority, request.MaxPreSendWait.Value, out notBefore))
                {
                    string notSentReason = "the cost bucket needs until " + notBefore.ToString("O") + ", over the "
                        + (long)request.MaxPreSendWait.Value.TotalMilliseconds + " ms wait budget; nothing was sent this round";
                    // After an unknown outcome the earlier send may have applied: a mutation stays Indeterminate.
                    bool indeterminate = unknownOutcome && request.IsMutation;
                    ShopifyCallOutcome stopped = indeterminate ? ShopifyCallOutcome.Indeterminate : ShopifyCallOutcome.NotSent;
                    if (indeterminate)
                    {
                        string stoppedSnippet = Snippet(last.Body);
                        LogEvent(ShopifyGraphQlLogKind.IndeterminateOutcome, MessageType.Critical, request.OperationName, last.Status,
                            $"Shopify GraphQL {request.OperationName} outcome UNKNOWN: an earlier send met HTTP {last.Status} and the resend was stopped ({notSentReason}); not resent, reconcile before acting again. Body: {stoppedSnippet}",
                            stoppedSnippet, null);
                    }
                    else
                    {
                        LogEvent(ShopifyGraphQlLogKind.NotSent, MessageType.Warning, request.OperationName, last.Status,
                            $"Shopify GraphQL {request.OperationName} not sent: {notSentReason}", null, null);
                    }
                    return (reserved, TimeSpan.Zero, new ShopifyGraphQlFinalResult(stopped, (last.Status, last.Body, last.Response), notSentReason, last.Throttled,
                        null, sends, notBefore));
                }
                preWait = notBefore - reservedAt;
            }
            else
            {
                preWait = _options.CostBucket.Reserve(reserved, reservedAt, request.Priority, _options.MaxPreThrottleWait);
            }
            return (reserved, preWait, null);
        }

        private async Task<Attempt> ScheduleAsync(string url, ShopifyGraphQlRequest request, double reserved, TimeSpan preWait, CancellationToken cancellationToken)
        {
            try
            {
                if (preWait > TimeSpan.Zero)
                {
                    await _options.Delay(preWait, cancellationToken).ConfigureAwait(false);
                }
                return await _options.Scheduler.ScheduleAsync(request.OperationName,
                    token => SendOnceAsync(url, request, token), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _options.CostBucket.Release(reserved, request.Priority);
            }
        }

        private async Task<Attempt> SendOnceAsync(string url, ShopifyGraphQlRequest request, CancellationToken cancellationToken)
        {
            string token = await _store.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException("IShopifyStoreContext returned no access token for " + _store.ShopDomain + ".");
            }
            using (HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, url))
            {
                message.Headers.Add(AccessTokenHeader, token);
                message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                message.Content = new StringContent(request.ToJson(), Encoding.UTF8, "application/json");
                HttpResponseMessage response;
                try
                {
                    response = await _http.SendAsync(message, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (HttpRequestException ex)
                {
                    LogEvent(ShopifyGraphQlLogKind.NetworkFailure, MessageType.Warning, request.OperationName, 0,
                        $"Shopify GraphQL {request.OperationName} network failure", null, ex);
                    return Attempt.Network(ex);
                }
                catch (TaskCanceledException ex)
                {
                    LogEvent(ShopifyGraphQlLogKind.Timeout, MessageType.Warning, request.OperationName, 0,
                        $"Shopify GraphQL {request.OperationName} timed out", null, ex);
                    return Attempt.Network(ex);
                }
                using (response)
                {
                    string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    int status = (int)response.StatusCode;
                    ShopifyGraphQlResponse? parsed = null;
                    JsonException? parseError = null;
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        try
                        {
                            parsed = new ShopifyGraphQlResponse(status, body);
                        }
                        catch (JsonException ex)
                        {
                            string snippet = Snippet(body);
                            LogNonJsonBody(request.OperationName, status, snippet, ex);
                            parseError = ex;
                        }
                    }
                    return new Attempt(status, body, parsed, response.Headers.RetryAfter, null, parseError);
                }
            }
        }

        private async Task WaitForRetryAsync(ShopifyGraphQlRequest request, Attempt result, ShopifyRetryDecision decision, int lastStatus, CancellationToken cancellationToken)
        {
            LogEvent(ShopifyGraphQlLogKind.Retry, MessageType.Warning, request.OperationName, lastStatus,
                $"Shopify GraphQL {request.OperationName} retrying after {decision.Reason} (HTTP {lastStatus}) in {(long)decision.Delay.TotalMilliseconds} ms",
                null, result.NetworkError);
            if (decision.Delay > TimeSpan.Zero)
            {
                await _options.Delay(decision.Delay, cancellationToken).ConfigureAwait(false);
            }
        }

        private sealed class Attempt
        {
            public Attempt(int status, string? body, ShopifyGraphQlResponse? response, RetryConditionHeaderValue? retryAfter,
                Exception? networkError, Exception? parseError)
            {
                Status = status;
                Body = body;
                Response = response;
                RetryAfter = retryAfter;
                NetworkError = networkError;
                ParseError = parseError;
            }

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string? Body { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public Exception? NetworkError { get; }
            [System.Text.Json.Serialization.JsonPropertyOrder(5)]
            public Exception? ParseError { get; }
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public ShopifyGraphQlResponse? Response { get; }
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public RetryConditionHeaderValue? RetryAfter { get; }
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public int Status { get; }
            public static Attempt Network(Exception ex) => new Attempt(0, null, null, null, ex, null);
        }
    }
}
