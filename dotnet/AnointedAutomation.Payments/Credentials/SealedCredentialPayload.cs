// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Holds the sealed secret payload of a credential set.
    /// </summary>
    public sealed class SealedCredentialPayload
    {
        /// <summary>
        /// Creates a sealed credential payload.
        /// </summary>
        /// <param name="keyVersion">The master key version used to seal the secrets; must be at least 1.</param>
        /// <param name="nonce">The 12-byte GCM nonce used to seal the secrets.</param>
        /// <param name="sealedSecrets">The sealed secret payload (ciphertext followed by tag).</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="keyVersion"/> is less than 1.</exception>
        /// <exception cref="ArgumentException"><paramref name="nonce"/> is not 12 bytes.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="nonce"/> or <paramref name="sealedSecrets"/> is null.</exception>
        public SealedCredentialPayload(int keyVersion, byte[] nonce, byte[] sealedSecrets)
        {
            if (keyVersion < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(keyVersion), keyVersion, "The key version must be at least 1.");
            }

            ArgumentNullException.ThrowIfNull(nonce);
            if (nonce.Length != 12)
            {
                throw new ArgumentException("The nonce must be exactly 12 bytes.", nameof(nonce));
            }

            ArgumentNullException.ThrowIfNull(sealedSecrets);
            KeyVersion = keyVersion;
            Nonce = nonce;
            SealedSecrets = sealedSecrets;
        }

        /// <summary>
        /// Gets the master key version used to seal the secrets.
        /// </summary>
        public int KeyVersion { get; }

        /// <summary>
        /// Gets the 12-byte GCM nonce used to seal the secrets.
        /// </summary>
        public byte[] Nonce { get; }

        /// <summary>
        /// Gets the sealed secret payload (ciphertext followed by tag).
        /// </summary>
        public byte[] SealedSecrets { get; }
    }
}
