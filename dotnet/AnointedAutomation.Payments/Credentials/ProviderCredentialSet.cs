// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
        /// <param name="key">The provider, owner and mode this credential set belongs to.</param>
        /// <param name="active">Whether this credential set is the active one for its provider, owner and mode.</param>
        /// <param name="payload">The key version, nonce and sealed secret payload.</param>
        /// <param name="publicSettings">The non-secret settings that remain readable; not null.</param>
        /// <param name="createdAtUtc">When the record was created, in UTC.</param>
        /// <param name="rotatedAtUtc">When the secrets were last resealed to a newer key version, in UTC, or null.</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty or whitespace or a time is not UTC.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="key"/>, <paramref name="payload"/> or <paramref name="publicSettings"/> is null.</exception>
        public ProviderCredentialSet(
            string id,
            ProviderCredentialKey key,
            bool active,
            SealedCredentialPayload payload,
            IReadOnlyDictionary<string, string> publicSettings,
            DateTime createdAtUtc,
            DateTime? rotatedAtUtc)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The credential set id must not be empty.", nameof(id));
            }

            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(payload);
            ArgumentNullException.ThrowIfNull(publicSettings);

            if (createdAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The creation time must be UTC.", nameof(createdAtUtc));
            }

            if (rotatedAtUtc.HasValue && rotatedAtUtc.Value.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The rotation time must be UTC.", nameof(rotatedAtUtc));
            }

            Active = active;
            CreatedAtUtc = createdAtUtc;
            Id = id;
            KeyVersion = payload.KeyVersion;
            Mode = key.Mode;
            Nonce = (byte[])payload.Nonce.Clone();
            OwnerId = key.OwnerId;
            Provider = key.Provider;
            PublicSettings = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(publicSettings, StringComparer.Ordinal));
            RotatedAtUtc = rotatedAtUtc;
            SealedSecrets = (byte[])payload.SealedSecrets.Clone();
        }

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
    }
}
