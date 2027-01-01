// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Thrown when no active provider credential set exists for the exact requested provider, owner and mode.
    /// No fallback is performed.
    /// </summary>
    public sealed class ProviderCredentialsMissingException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="provider">The requested payment provider.</param>
        /// <param name="ownerId">The requested owner identifier.</param>
        /// <param name="mode">The requested mode.</param>
        public ProviderCredentialsMissingException(PaymentProvider provider, string ownerId, PaymentMode mode)
            : base("No active provider credentials exist for provider " + provider + ", ownerId '" + ownerId + "', mode " + mode + ".")
        {
            Provider = provider;
            OwnerId = ownerId;
            Mode = mode;
        }

        /// <summary>
        /// Gets the requested mode.
        /// </summary>
        public PaymentMode Mode { get; }

        /// <summary>
        /// Gets the requested owner identifier.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// Gets the requested payment provider.
        /// </summary>
        public PaymentProvider Provider { get; }
    }
}
