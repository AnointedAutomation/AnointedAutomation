// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{
    /// <summary>
    /// Remembers Logout Token ids (<c>jti</c>) so a retried logout is answered 200 without running your handler
    /// twice. Register your own implementation (for example over Redis) on <c>AnointedAutomationOptions.LogoutReplayStore</c> when
    /// the app runs on more than one instance.
    /// </summary>
    public interface IAnointedLogoutReplayStore
    {

        /// <summary>Forgets a jti, so a retry after a failed handler runs again.</summary>
        /// <param name="jti">The token id.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>A task that completes when the entry is gone.</returns>
        Task RemoveAsync(string jti, CancellationToken cancellationToken);
        /// <summary>Records a jti atomically.</summary>
        /// <param name="jti">The token id.</param>
        /// <param name="rememberUntil">When the entry may be forgotten.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the jti was new; false when it was already recorded.</returns>
        Task<bool> TryAddAsync(string jti, DateTimeOffset rememberUntil, CancellationToken cancellationToken);
    }
}
