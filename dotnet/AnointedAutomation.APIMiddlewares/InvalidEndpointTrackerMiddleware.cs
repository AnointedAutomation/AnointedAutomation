// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2026-11-29 00:00:00
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware
{
    /// <summary>
    /// Middleware for tracking invalid endpoint access attempts. Failures are counted per IP in a sliding window
    /// (<see cref="InvalidEndpointTrackerOptions.AttemptWindow"/>); reaching
    /// <see cref="InvalidEndpointTrackerOptions.MaxAttemptsPerWindow"/> inside one window bans the IP for
    /// <see cref="InvalidEndpointTrackerOptions.BanDuration"/>, longer for a repeat offender. A request to a path
    /// ending in .env is the one permanent ban.
    /// </summary>
    public class InvalidEndpointTrackerMiddleware
    {

        private const string Source = "InvalidEndpointTracker";

        private static readonly ConcurrentDictionary<string, IpAttempts> _failedAttempts = new ConcurrentDictionary<string, IpAttempts>(StringComparer.Ordinal);
        private static readonly ConcurrentDictionary<string, Offense> _offenses = new ConcurrentDictionary<string, Offense>(StringComparer.Ordinal);
        private static long _lastSweepTicks;

        private readonly RequestDelegate _next;
        private readonly InvalidEndpointTrackerOptions _options;

        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidEndpointTrackerMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="options">The options; every value is required (see <see cref="InvalidEndpointTrackerOptions.Validate"/>).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an option is missing or unusable.</exception>
        public InvalidEndpointTrackerMiddleware(RequestDelegate next, InvalidEndpointTrackerOptions options)
            : this(next, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidEndpointTrackerMiddleware"/> class with an explicit clock.
        /// </summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="options">The options; every value is required (see <see cref="InvalidEndpointTrackerOptions.Validate"/>).</param>
        /// <param name="timeProvider">The clock to use; null falls back to the options clock or <see cref="TimeProvider.System"/>.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an option is missing or unusable.</exception>
        public InvalidEndpointTrackerMiddleware(RequestDelegate next, InvalidEndpointTrackerOptions options, TimeProvider? timeProvider)
        {
            ArgumentNullException.ThrowIfNull(next);
            ArgumentNullException.ThrowIfNull(options);
            options.Validate();
            _next = next;
            _options = options;
            TimeProvider resolved;
            if (timeProvider != null)
            {
                resolved = timeProvider;
            }
            else if (options.TimeProvider != null)
            {
                resolved = options.TimeProvider;
            }
            else if (options.Clock != null)
            {
                resolved = options.Clock;
            }
            else if (options.clock != null)
            {
                resolved = options.clock;
            }
            else if (IPBlacklist.Time != null)
            {
                resolved = IPBlacklist.Time;
            }
            else
            {
                resolved = TimeProvider.System;
            }
            TimeProvider = resolved;
        }

        /// <summary>Alias for <see cref="TimeProvider"/>.</summary>
        public TimeProvider Clock { get => TimeProvider; set => TimeProvider = value; }

        /// <summary>Alias for <see cref="TimeProvider"/>.</summary>
        public TimeProvider clock { get => TimeProvider; set => TimeProvider = value; }

        /// <summary>
        /// Gets or sets the clock used for attempts, pruning, sweeps and offense tracking. Defaults to
        /// <see cref="TimeProvider.System"/> when not supplied. Assigning a test clock isolates this tracker from
        /// other instances.
        /// </summary>
        public TimeProvider TimeProvider { get; set; }

        /// <summary>Gets how many IPs currently have a window entry (used by tests).</summary>
        internal static int TrackedIpCount
        {
            get { return _failedAttempts.Count; }
        }

        // Method to clear failed attempts (for testing purposes)
        /// <summary>
        /// Clears all tracked failed attempts and offense history (used for testing purposes and by the admin unban-all action).
        /// </summary>
        public static void ClearFailedAttempts()
        {
            _failedAttempts.Clear();
            _offenses.Clear();
            Interlocked.Exchange(ref _lastSweepTicks, 0);
        }

        /// <summary>
        /// Invokes the middleware to track and handle invalid endpoint access attempts.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            SweepIfDue();

            string clientIP = ApiUtility.GetClientPublicIPAddress(context);
            string requestedPath = context.Request.Path;

            string? trustedCaller = null;
            if (IPBlacklist.IsIPBlocked(clientIP, TimeProvider))
            {
                trustedCaller = await TrustedCallerResolver.ResolveFromServicesAsync(context, clientIP, Source);
                if (trustedCaller == null)
                {
                    context.Items[IPBlacklistMiddleware.SelfProducedForbiddenKey] = true;
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
                // Owner ruling: a request that authenticated successfully is never banned, so its ban is not enforced.
                if (TrustedCallerResolver.FirstIpBlacklistBypass(context))
                {
                    LogBanNotEnforced(clientIP, trustedCaller, context, TimeProvider);
                }
            }

            long originalResponseLength = await InvokeAndCaptureAsync(context);

            await EvaluateResponseAsync(context, clientIP, requestedPath, originalResponseLength, trustedCaller);
        }

        /// <summary>
        /// Gets how many failures from an IP are inside the current window (used by tests).
        /// </summary>
        /// <param name="ipAddress">The IP address.</param>
        /// <returns>The count, 0 when none.</returns>
        internal int GetAttemptCount(string ipAddress)
        {
            IpAttempts? attempts;
            if (!_failedAttempts.TryGetValue(ipAddress, out attempts))
            {
                return 0;
            }
            lock (attempts.Gate)
            {
                Prune(attempts, TimeProvider.GetUtcNow());
                return attempts.Hits.Count;
            }
        }

        // BanDuration * RepeatBanMultiplier^(offense - 1), capped at MaxBanDuration without overflowing.
        private TimeSpan BanLength(int offense)
        {
            double ticks = _options.BanDuration.Ticks * Math.Pow(_options.RepeatBanMultiplier, offense - 1);
            if (double.IsInfinity(ticks) || ticks >= _options.MaxBanDuration.Ticks)
            {
                return _options.MaxBanDuration;
            }
            return TimeSpan.FromTicks((long)ticks);
        }

        // A signed-in caller that is refused is not probing, so it must not count toward a ban.
        private bool CarriedCredentials(HttpRequest request)
        {
            if (!string.IsNullOrEmpty(request.Headers.Authorization.ToString()))
            {
                return true;
            }
            string? cookie;
            return request.Cookies.TryGetValue(_options.RequireAuthCookieName(), out cookie) && !string.IsNullOrEmpty(cookie);
        }

        private async Task EvaluateResponseAsync(HttpContext context, string clientIP, string requestedPath, long originalResponseLength, string? trustedCaller)
        {
            int statusCode = context.Response.StatusCode;
            // In ASP.NET Core 2.x a truly non-existent endpoint answers 404 with no body and no controller/action
            // executed. The root path "/" is valid even without an explicit endpoint, so it is never tracked.
            if (IsNonExistentEndpoint(statusCode, originalResponseLength, requestedPath))
            {
                if (await IsTrustedAsync(context, clientIP, trustedCaller))
                {
                    return;
                }
                RecordFailedAttempt(clientIP, requestedPath);
                return;
            }

            if (statusCode == StatusCodes.Status401Unauthorized)
            {
                await HandleUnauthorizedAsync(context, clientIP, requestedPath, trustedCaller);
            }
            else if (statusCode == StatusCodes.Status403Forbidden)
            {
                await HandleForbiddenAsync(context, clientIP, requestedPath, trustedCaller);
            }
        }

        private async Task HandleForbiddenAsync(HttpContext context, string clientIP, string requestedPath, string? trustedCaller)
        {
            if (context.Items.ContainsKey(IPBlacklistMiddleware.SelfProducedForbiddenKey)
                || CarriedCredentials(context.Request)
                || await IsTrustedAsync(context, clientIP, trustedCaller))
            {
                return;
            }
            IPBlacklistMiddleware.AddLog(LogMessage.Informational(
                $"{AddressLog.ForLog(clientIP)} attempted to access {requestedPath} and was forbidden."));
            RecordFailedAttempt(clientIP, requestedPath);
        }

        private async Task HandleUnauthorizedAsync(HttpContext context, string clientIP, string requestedPath, string? trustedCaller)
        {
            if (CarriedCredentials(context.Request) || await IsTrustedAsync(context, clientIP, trustedCaller))
            {
                return;
            }
            IPBlacklistMiddleware.AddLog(LogMessage.Informational(
                $"{AddressLog.ForLog(clientIP)} attempted to access {requestedPath} and was not authorized."));
            RecordFailedAttempt(clientIP, requestedPath);
        }

        private async Task<long> InvokeAndCaptureAsync(HttpContext context)
        {
            Stream originalBodyStream = context.Response.Body;
            long originalResponseLength = 0;
            try
            {
                // Temporarily swap the body so the response written by the next middleware can be measured and copied back.
                using (MemoryStream responseBody = new MemoryStream())
                {
                    context.Response.Body = responseBody;
                    await _next(context);
                    originalResponseLength = responseBody.Length;
                    responseBody.Seek(0, SeekOrigin.Begin);
                    await responseBody.CopyToAsync(originalBodyStream, context.RequestAborted);
                }
            }
            finally
            {
                context.Response.Body = originalBodyStream;
            }
            return originalResponseLength;
        }

        private static bool IsNonExistentEndpoint(int statusCode, long responseLength, string requestedPath)
        {
            return statusCode == StatusCodes.Status404NotFound
                && responseLength == 0
                && !string.Equals(requestedPath, "/", StringComparison.Ordinal);
        }

        // A trusted caller (BotDefenseOptions.TrustedCaller) is never counted toward a ban. The hook runs at most once per request.
        private static async Task<bool> IsTrustedAsync(HttpContext context, string clientIP, string? alreadyResolved)
        {
            if (alreadyResolved != null)
            {
                return true;
            }
            string? trustedCaller = await TrustedCallerResolver.ResolveFromServicesAsync(context, clientIP, Source);
            return trustedCaller != null;
        }

        private static void LogBanNotEnforced(string clientIP, string trustedCaller, HttpContext context, TimeProvider clock)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "InvalidEndpointTracker: ban on " + AddressLog.ForLog(clientIP) + " (" + IPBlacklist.GetBlockReason(clientIP, clock) + ") NOT enforced for trusted caller " + trustedCaller + " " + ApiUtility.DescribeRequest(context) + "."));
        }

        private TimeSpan OffenseMemory()
        {
            return TimeSpan.FromTicks(_options.MaxBanDuration.Ticks > long.MaxValue / 2 ? long.MaxValue : _options.MaxBanDuration.Ticks * 2);
        }

        // Caller holds the gate.
        private void Prune(IpAttempts attempts, DateTimeOffset now)
        {
            while (attempts.Hits.Count > 0 && now - attempts.Hits.Peek().Key >= _options.AttemptWindow)
            {
                attempts.Hits.Dequeue();
            }
        }

        /// <summary>
        /// Records a failed attempt and bans the IP when it reaches the maximum inside the window.
        /// </summary>
        /// <param name="ipAddress">The IP address making the attempt.</param>
        /// <param name="requestedPath">The path that was attempted to be accessed.</param>
        private void RecordFailedAttempt(string ipAddress, string requestedPath)
        {
            if (requestedPath.EndsWith(".env"))
            {
                IPBlacklist.AddBannedIP(ipAddress, $"Blocked for unauthorized access attempt onto secure path: {requestedPath}.");
                IPBlacklistMiddleware.AddLog(LogMessage.Warning($"IP {AddressLog.ForLog(ipAddress)} banned: requested {requestedPath} (.env probe)."));
                return;
            }

            DateTimeOffset now = TimeProvider.GetUtcNow();
            int count;
            string[] paths;
            while (true)
            {
                IpAttempts attempts = _failedAttempts.GetOrAdd(ipAddress, key => new IpAttempts());
                lock (attempts.Gate)
                {
                    if (attempts.Evicted)
                    {
                        continue;
                    }
                    Prune(attempts, now);
                    attempts.Hits.Enqueue(new KeyValuePair<DateTimeOffset, string>(now, requestedPath));
                    while (attempts.Hits.Count > _options.MaxAttemptsPerWindow)
                    {
                        attempts.Hits.Dequeue();
                    }
                    count = attempts.Hits.Count;
                    paths = attempts.Hits.Select(hit => hit.Value).Distinct(StringComparer.Ordinal).ToArray();
                    if (count >= _options.MaxAttemptsPerWindow)
                    {
                        attempts.Evicted = true;
                        _failedAttempts.TryRemove(new KeyValuePair<string, IpAttempts>(ipAddress, attempts));
                    }
                }
                break;
            }

            IPBlacklistMiddleware.AddLog(
                LogMessage.Informational(
                    $"{AddressLog.ForLog(ipAddress)} attempted to access {requestedPath}. Attempts in the last {_options.AttemptWindow}: {count}. Distinct paths: {paths.Length}."
                )
            );

            if (count >= _options.MaxAttemptsPerWindow)
            {
                string allPaths = string.Join(", ", paths);
                Offense offense = _offenses.AddOrUpdate(
                    ipAddress,
                    key => new Offense(1, now),
                    (key, existing) => new Offense(now - existing.LastBanAt > OffenseMemory() ? 1 : existing.Count + 1, now));
                TimeSpan duration = BanLength(offense.Count);
                IPBlacklist.AddBannedIP(
                    ipAddress,
                    $"Blocked after repeated unauthorized attempts on paths: {allPaths}. Failed attempts in {_options.AttemptWindow}: {count}. Ban {offense.Count}, lasts {duration}.",
                    duration,
                    TimeProvider
                );
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Warning(
                        $"IP {AddressLog.ForLog(ipAddress)} banned for {duration} (ban {offense.Count}) after {count} failed attempts in {_options.AttemptWindow} on {paths.Length} distinct path(s): {allPaths}"
                    )
                );
            }
        }

        /// <summary>
        /// Once per window: drops IPs with no failure inside the window, offense records past their memory, and
        /// expired bans, so the dictionaries only hold IPs that were recently active.
        /// </summary>
        private void SweepIfDue()
        {
            DateTimeOffset now = TimeProvider.GetUtcNow();
            long last = Interlocked.Read(ref _lastSweepTicks);
            if (now.UtcTicks - last < _options.AttemptWindow.Ticks)
            {
                return;
            }
            if (Interlocked.CompareExchange(ref _lastSweepTicks, now.UtcTicks, last) != last)
            {
                return;
            }

            foreach (KeyValuePair<string, IpAttempts> pair in _failedAttempts)
            {
                lock (pair.Value.Gate)
                {
                    Prune(pair.Value, now);
                    if (pair.Value.Hits.Count == 0)
                    {
                        pair.Value.Evicted = true;
                        _failedAttempts.TryRemove(pair);
                    }
                }
            }
            TimeSpan memory = OffenseMemory();
            foreach (KeyValuePair<string, Offense> pair in _offenses)
            {
                if (now - pair.Value.LastBanAt > memory)
                {
                    _offenses.TryRemove(pair);
                }
            }
            IPBlacklist.RemoveExpired(TimeProvider);
        }
        private sealed class IpAttempts
        {
            internal readonly object Gate = new object();
            internal readonly Queue<KeyValuePair<DateTimeOffset, string>> Hits = new Queue<KeyValuePair<DateTimeOffset, string>>();
            internal bool Evicted;
        }

        private sealed class Offense
        {
            internal Offense(int count, DateTimeOffset lastBanAt)
            {
                Count = count;
                LastBanAt = lastBanAt;
            }

            internal int Count { get; }

            internal DateTimeOffset LastBanAt { get; }
        }
    }
}
