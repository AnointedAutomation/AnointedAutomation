// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-30 00:00:00 Jesus is King ✝️
using System;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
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
        /// <summary>
        /// Runs the hook. Null when no hook is set, the hook returns a blank id, or it throws (logged at Error, fail closed).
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
            string? id;
            try
            {
                id = await hook(context);
            }
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Error(
                    source + " TrustedCaller hook threw for " + (ip == null ? "(no client address)" : ip) + " " + APIUtility.DescribeRequest(context)
                    + "; treating the caller as untrusted.", ex));
                return null;
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }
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
    }
}
