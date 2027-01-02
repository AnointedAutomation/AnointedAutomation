// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Inspects a resolved secret at execution time to report the identity and privileges it has
    /// on an endpoint. Implementations perform the provider specific connection check.
    /// </summary>
    public interface ICredentialIdentityInspector
    {
        /// <summary>Inspects a credential for one connection profile and role.</summary>
        /// <param name="profile">The connection profile.</param>
        /// <param name="role">The role being probed.</param>
        /// <param name="secret">The resolved secret, held in memory only.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The identity and privilege information.</returns>
        Task<CredentialIdentityInfo> InspectAsync(ConnectionProfile profile, CredentialRole role, string secret, CancellationToken cancellationToken = default);
    }
}
