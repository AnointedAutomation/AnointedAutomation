// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// The resolved active credential set and its opened secrets for one exact provider, owner and mode.
    /// </summary>
    public sealed class ResolvedProviderCredentials
    {
        /// <summary>
        /// Creates a resolved credential result.
        /// </summary>
        /// <param name="set">The active credential set record.</param>
        /// <param name="secrets">The opened secrets for the record.</param>
        /// <exception cref="ArgumentNullException"><paramref name="set"/> or <paramref name="secrets"/> is null.</exception>
        public ResolvedProviderCredentials(ProviderCredentialSet set, ProviderSecrets secrets)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(secrets);
            Set = set;
            Secrets = secrets;
        }

        /// <summary>
        /// Gets the opened secrets for the record.
        /// </summary>
        public ProviderSecrets Secrets { get; }

        /// <summary>
        /// Gets the active credential set record.
        /// </summary>
        public ProviderCredentialSet Set { get; }
    }
}
