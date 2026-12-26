// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>
    /// The one place that runs <see cref="BotDefenseOptions.TrustedCaller"/>, shared by <see cref="BotDefenseMiddleware"/> and
    /// <see cref="InvalidEndpointTrackerMiddleware"/>, so a caller that authenticated successfully is never banned by either.
    /// </summary>
    internal static class TrustedCallerResolver
    {
        // Per-request cache in HttpContext.Items: the hook (and its Error log) runs at most once per request across every middleware.
        internal static readonly object CacheKey = new object();

        private static readonly object IpBlacklistBypassLoggedKey = new object();

        /// <summary>
        /// True the first time in a request that a trusted caller's <see cref="Objects.IPBlacklist"/> ban is bypassed, so
        /// <see cref="IPBlacklistMiddleware"/> and <see cref="InvalidEndpointTrackerMiddleware"/> log that Warning only once.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>True when the Warning should be logged now.</returns>
        internal static bool FirstIpBlacklistBypass(HttpContext context)
        {
            if (context.Items.ContainsKey(IpBlacklistBypassLoggedKey))
            {
                return false;
            }
            context.Items[IpBlacklistBypassLoggedKey] = true;
            return true;
        }

        /// <summary>
        /// Runs the hook. Null when no hook is set, the hook returns a blank id, or it throws (logged at Error, fail closed); a cancelled request rethrows. Cached per request.
        /// </summary>
        /// <param name="hook">The configured hook, or null when none is set.</param>
        /// <param name="context">The HTTP context.</param>
        /// <param name="ip">The client IP for the log, or null when unknown.</param>
        /// <param name="source">The middleware name for the log.</param>
        /// <returns>The trusted caller id, or null.</returns>
        internal static async Task<string?> ResolveAsync(Func<HttpContext, Task<string?>>? hook, HttpContext context, string? ip, string source)
        {
            if (hook == null)
            {
                return null;
            }
            object? cached;
            context.Items.TryGetValue(CacheKey, out cached);
            Resolved? resolved = cached as Resolved;
            if (resolved != null)
            {
                return resolved.Id;
            }
            string? id = await RunHookAsync(hook, context, ip, source);
            context.Items[CacheKey] = new Resolved(id);
            return id;
        }

        /// <summary>
        /// Runs the hook registered on <see cref="BotDefenseOptions"/> in the request's services. Null when BotDefense options are
        /// not registered (no hook), or as <see cref="ResolveAsync(Func{HttpContext, Task{string}}, HttpContext, string, string)"/>.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <param name="ip">The client IP for the log, or null when unknown.</param>
        /// <param name="source">The middleware name for the log.</param>
        /// <returns>The trusted caller id, or null.</returns>
        internal static Task<string?> ResolveFromServicesAsync(HttpContext context, string? ip, string source)
        {
            IOptions<BotDefenseOptions>? options = context.RequestServices == null ? null : context.RequestServices.GetService<IOptions<BotDefenseOptions>>();
            if (options == null)
            {
                return Task.FromResult<string?>(null);
            }
            return ResolveAsync(options.Value.TrustedCaller, context, ip, source);
        }

        private static string? FailClosed(Exception ex, HttpContext context, string? ip, string source)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Error(
                source + " TrustedCaller hook threw for " + (ip == null ? "(no client address)" : ip) + " " + ApiUtility.DescribeRequest(context)
                + "; treating the caller as untrusted.", ex));
            return null;
        }

        private static async Task<string?> RunHookAsync(Func<HttpContext, Task<string?>> hook, HttpContext context, string? ip, string source)
        {
            string? id;
            try
            {
                id = await hook(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client went away: not a hook failure, so it is neither logged as one nor cached as untrusted.
                throw;
            }
            catch (InvalidOperationException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            catch (IOException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            catch (ArgumentException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            catch (HttpRequestException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            catch (JsonException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            catch (FormatException ex)
            {
                return FailClosed(ex, context, ip, source);
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }
            return id;
        }

        private sealed class Resolved
        {
            internal Resolved(string? id)
            {
                Id = id;
            }

            internal string? Id { get; }
        }
    }
}
