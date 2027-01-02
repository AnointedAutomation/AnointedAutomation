// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>
    /// Where temporary bans live. The package ships <see cref="InMemoryBanStore"/>; implement this interface over
    /// Mongo, Redis or any shared store to keep bans across restarts and instances. Implementations may throw on
    /// failure: the middleware logs it at Error and applies <see cref="BotDefenseOptions.BlockWhenBanStoreFails"/>.
    /// </summary>
    public interface IBanStore
    {

        /// <summary>
        /// Bans an IP until the duration passes. Banning an already banned IP extends the ban.
        /// <see cref="TimeSpan.MaxValue"/> means a permanent ban: stores must treat it as never expiring (no date arithmetic overflow).
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="reason">Why.</param>
        /// <param name="category">The rule family; stored so the ban list can tell a honeypot ban from a manual one.</param>
        /// <param name="path">The request path that caused the ban, or null.</param>
        /// <param name="userAgent">The User-Agent of that request, or null.</param>
        /// <param name="duration">How long.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>A task.</returns>
        Task BanAsync(string ip, string reason, BanCategory category, string? path, string? userAgent, TimeSpan duration, CancellationToken cancellationToken);
        /// <summary>
        /// Gets the active ban for an IP.
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The active ban, or null when the IP is not banned (expired bans must read as null).</returns>
        Task<BanRecord?> GetBanAsync(string ip, CancellationToken cancellationToken);

        /// <summary>
        /// Removes a ban.
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>A task.</returns>
        Task UnbanAsync(string ip, CancellationToken cancellationToken);
    }
}
