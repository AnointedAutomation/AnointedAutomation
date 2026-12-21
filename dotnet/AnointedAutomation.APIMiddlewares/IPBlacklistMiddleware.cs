// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware
{
    /// <summary>
    /// Middleware for blocking blacklisted IP addresses from accessing the API.
    /// </summary>
    public class IPBlacklistMiddleware
    {
        /// <summary>The most log messages kept in the in-memory buffer; older ones are dropped first.</summary>
        public const int MaxBufferedLogs = 1000;

        /// <summary>The <see cref="HttpContext.Items"/> key set when this library middleware answered 403 itself, so a tracker upstream does not count its own block as a failed attempt.</summary>
        internal const string SelfProducedForbiddenKey = "AnointedAutomation.APIMiddleware.SelfProduced403";

        private static readonly ConcurrentQueue<LogMessage> middlewareLogs = new ConcurrentQueue<LogMessage>();
        private readonly RequestDelegate _next;

        /// <summary>
        /// Initializes a new instance of the <see cref="IPBlacklistMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        public IPBlacklistMiddleware(RequestDelegate next)
        {
            ArgumentNullException.ThrowIfNull(next);
            _next = next;
        }

        /// <summary>
        /// Event triggered when a log message is added.
        /// </summary>
        public static event EventHandler<LogMessageEventArgs>? LogAdded;

        /// <summary>
        /// Event triggered when logs are cleared.
        /// </summary>
        public static event EventHandler? LogCleared;

        /// <summary>
        /// Adds a log message to the middleware logs. The buffer keeps at most <see cref="MaxBufferedLogs"/> messages
        /// (oldest dropped first); every message also reaches <see cref="LogMessage.LogAdded"/> when it is created.
        /// </summary>
        /// <param name="logMessage">The log message to add.</param>
        public static void AddLog(LogMessage logMessage)
        {
            ArgumentNullException.ThrowIfNull(logMessage);
            middlewareLogs.Enqueue(logMessage);
            while (middlewareLogs.Count > MaxBufferedLogs)
            {
                if (!middlewareLogs.TryDequeue(out LogMessage? _))
                {
                    break;
                }
            }
            LogAdded?.Invoke(null, new LogMessageEventArgs(logMessage));
        }

        /// <summary>
        /// Clears all middleware logs and event handlers.
        /// </summary>
        public static void ClearLogs()
        {
            LogCleared?.Invoke(null, EventArgs.Empty);
            middlewareLogs.Clear();
            // Clear all event handlers for test isolation
            LogAdded = null;
            LogCleared = null;
        }

        /// <summary>
        /// Gets all middleware logs.
        /// </summary>
        /// <returns>A list of all log messages.</returns>
        public static IList<LogMessage> GetLogs()
        {
            return middlewareLogs.ToList();
        }

        /// <summary>
        /// Invokes the middleware to check if the client IP is blacklisted.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            string clientIP = APIUtility.GetClientPublicIPAddress(context);

            if (IPBlacklist.IsIPBlocked(clientIP))
            {
                string? trustedCaller = await TrustedCallerResolver.ResolveFromServicesAsync(context, clientIP, "IPBlacklist");
                if (trustedCaller != null)
                {
                    // Owner ruling: a request that authenticated successfully is never banned, so its ban is not enforced.
                    if (TrustedCallerResolver.FirstIpBlacklistBypass(context))
                    {
                        AddLog(LogMessage.Warning(
                            "IPBlacklist: ban on " + clientIP + " (" + IPBlacklist.GetBlockReason(clientIP) + ") NOT enforced for trusted caller " + trustedCaller + " " + APIUtility.DescribeRequest(context) + "."));
                    }
                    await _next(context);
                    return;
                }
                context.Items[SelfProducedForbiddenKey] = true;
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                AddLog(LogMessage.General($"{clientIP} is blocked.")); // Example log addition
                return;
            }

            await _next(context);
        }
    }
}
