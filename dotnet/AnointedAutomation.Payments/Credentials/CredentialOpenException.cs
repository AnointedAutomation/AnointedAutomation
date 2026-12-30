// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Thrown when a stored provider credential set cannot be opened with the available key material.
    /// The message names the record identity only; it never contains secret values or key bytes.
    /// </summary>
    public sealed class CredentialOpenException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="credentialId">The credential set identifier.</param>
        /// <param name="provider">The payment provider.</param>
        /// <param name="ownerId">The owner identifier.</param>
        /// <param name="keyVersion">The key version that failed to open.</param>
        public CredentialOpenException(string credentialId, PaymentProvider provider, string ownerId, int keyVersion)
            : base("Provider credentials failed to open for credentialId '" + credentialId + "', provider " + provider + ", ownerId '" + ownerId + "', keyVersion " + keyVersion + ".")
        {
            CredentialId = credentialId;
            Provider = provider;
            OwnerId = ownerId;
            KeyVersion = keyVersion;
        }

        /// <summary>
        /// Gets the credential set identifier.
        /// </summary>
        public string CredentialId { get; }

        /// <summary>
        /// Gets the key version that failed to open.
        /// </summary>
        public int KeyVersion { get; }

        /// <summary>
        /// Gets the owner identifier.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// Gets the payment provider.
        /// </summary>
        public PaymentProvider Provider { get; }
    }
}
