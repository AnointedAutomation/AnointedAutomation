// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{

    /// <summary>
    /// Asks Anointed Automation whether a user's session may continue. FAIL-OPEN: only an explicit
    /// "active: false" answer ends a session; every failure is <see cref="AnointedSessionOutcome.Unknown"/>.
    /// </summary>
    public interface IAnointedSessionStatus
    {
        /// <summary>Checks one user's session.</summary>
        /// <param name="userId">The Anointed Automation user id (the <c>sub</c> claim).</param>
        /// <param name="grant">True for a session that came from Sign in with Anointed Automation (it also ends when the user disconnected your app).</param>
        /// <param name="cancellationToken">Cancels the check.</param>
        /// <returns>The check; never throws for provider or network failures.</returns>
        Task<AnointedSessionCheck> CheckAsync(string userId, bool grant, CancellationToken cancellationToken);
    }
}
