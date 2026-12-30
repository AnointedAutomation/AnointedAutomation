// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Identifies the provider, owner and mode a credential set belongs to.
    /// </summary>
    public sealed class ProviderCredentialKey
    {
        /// <summary>
        /// Creates a credential key.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="ownerId">The owner (merchant or tenant) identifier; must not be null, empty or whitespace.</param>
        /// <param name="mode">The mode (test or live).</param>
        /// <exception cref="ArgumentException"><paramref name="ownerId"/> is null, empty or whitespace.</exception>
        public ProviderCredentialKey(PaymentProvider provider, string ownerId, PaymentMode mode)
        {
            if (string.IsNullOrWhiteSpace(ownerId))
            {
                throw new ArgumentException("The owner id must not be empty.", nameof(ownerId));
            }

            OwnerId = ownerId;
            Mode = mode;
            Provider = provider;
        }

        /// <summary>
        /// Gets the mode (test or live) this credential set applies to.
        /// </summary>
        public PaymentMode Mode { get; }

        /// <summary>
        /// Gets the owner (merchant or tenant) this credential set belongs to.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// Gets the payment provider this credential set belongs to.
        /// </summary>
        public PaymentProvider Provider { get; }
    }
}
