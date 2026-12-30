// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// An immutable, rehydratable record of one payment provider credential set owned by one owner in one mode.
    /// Public settings stay readable; secrets are stored only as a sealed blob.
    /// </summary>
    public sealed class ProviderCredentialSet
    {
        /// <summary>
        /// Creates a provider credential set. Used to construct a new sealed record and to rehydrate a stored one.
        /// </summary>
        /// <param name="id">The stable identifier of this credential set; must not be null, empty or whitespace.</param>
        /// <param name="provider">The payment provider this credential set belongs to.</param>
        /// <param name="ownerId">The owner (merchant or tenant) this credential set belongs to; must not be null, empty or whitespace.</param>
        /// <param name="mode">The mode (test or live) this credential set applies to.</param>
        /// <param name="active">Whether this credential set is the active one for its provider, owner and mode.</param>
        /// <param name="keyVersion">The master key version used to seal the secrets; must be at least 1.</param>
        /// <param name="nonce">The 12-byte GCM nonce used to seal the secrets.</param>
        /// <param name="sealedSecrets">The sealed secret payload (ciphertext followed by tag).</param>
        /// <param name="publicSettings">The non-secret settings that remain readable; not null.</param>
        /// <param name="createdAtUtc">When the record was created, in UTC.</param>
        /// <param name="rotatedAtUtc">When the secrets were last resealed to a newer key version, in UTC, or null.</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> or <paramref name="ownerId"/> is empty or whitespace, <paramref name="nonce"/> is not 12 bytes, or a time is not UTC.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="keyVersion"/> is less than 1.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="nonce"/>, <paramref name="sealedSecrets"/> or <paramref name="publicSettings"/> is null.</exception>
#pragma warning disable AA0019
        public ProviderCredentialSet(
            string id,
            PaymentProvider provider,
            string ownerId,
            PaymentMode mode,
            bool active,
            int keyVersion,
            byte[] nonce,
            byte[] sealedSecrets,
            IReadOnlyDictionary<string, string> publicSettings,
            DateTime createdAtUtc,
            DateTime? rotatedAtUtc)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The credential set id must not be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(ownerId))
            {
                throw new ArgumentException("The owner id must not be empty.", nameof(ownerId));
            }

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
            ArgumentNullException.ThrowIfNull(publicSettings);

            if (createdAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The creation time must be UTC.", nameof(createdAtUtc));
            }

            if (rotatedAtUtc.HasValue && rotatedAtUtc.Value.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The rotation time must be UTC.", nameof(rotatedAtUtc));
            }

            Id = id;
            Provider = provider;
            OwnerId = ownerId;
            Mode = mode;
            Active = active;
            KeyVersion = keyVersion;
            Nonce = Copy(nonce);
            SealedSecrets = Copy(sealedSecrets);
            PublicSettings = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(publicSettings, StringComparer.Ordinal));
            CreatedAtUtc = createdAtUtc;
            RotatedAtUtc = rotatedAtUtc;
        }
#pragma warning restore AA0019

        /// <summary>
        /// Gets whether this credential set is the active one for its provider, owner and mode.
        /// </summary>
        public bool Active { get; }

        /// <summary>
        /// Gets when the record was created, in UTC.
        /// </summary>
        public DateTime CreatedAtUtc { get; }

        /// <summary>
        /// Gets the stable identifier of this credential set.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Gets the master key version used to seal the secrets.
        /// </summary>
        public int KeyVersion { get; }

        /// <summary>
        /// Gets the mode (test or live) this credential set applies to.
        /// </summary>
        public PaymentMode Mode { get; }

        /// <summary>
        /// Gets the 12-byte GCM nonce used to seal the secrets.
        /// </summary>
        public byte[] Nonce { get; }

        /// <summary>
        /// Gets the owner (merchant or tenant) this credential set belongs to.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// Gets the payment provider this credential set belongs to.
        /// </summary>
        public PaymentProvider Provider { get; }

        /// <summary>
        /// Gets the non-secret settings that remain readable.
        /// </summary>
        public IReadOnlyDictionary<string, string> PublicSettings { get; }

        /// <summary>
        /// Gets when the secrets were last resealed to a newer key version, in UTC, or null when never rotated.
        /// </summary>
        public DateTime? RotatedAtUtc { get; }

        /// <summary>
        /// Gets the sealed secret payload (ciphertext followed by tag).
        /// </summary>
        public byte[] SealedSecrets { get; }

        private static byte[] Copy(byte[] value)
        {
            byte[] copy = new byte[value.Length];
            Buffer.BlockCopy(value, 0, copy, 0, value.Length);
            return copy;
        }
    }
}
