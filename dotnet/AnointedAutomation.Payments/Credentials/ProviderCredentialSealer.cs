// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Seals and opens provider credential secrets using versioned master keys. The master key bytes are supplied by
    /// the caller; this type reads no environment and stores no key material outside the supplied dictionary.
    /// </summary>
    public sealed class ProviderCredentialSealer
    {
        private const string KeyVersionLogPrefix = " keyVersion=";
        private const string OwnerIdLogPrefix = " ownerId=";
        private const string ProviderLogPrefix = " provider=";

        private readonly int currentKeyVersion;
        private readonly IReadOnlyDictionary<int, byte[]> keysByVersion;

        /// <summary>
        /// Creates a sealer over the given versioned master keys.
        /// </summary>
        /// <param name="keysByVersion">The master keys keyed by version; each key must be exactly 32 bytes.</param>
        /// <param name="currentKeyVersion">The version used for new seals and reseals; must exist in <paramref name="keysByVersion"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="keysByVersion"/> is null.</exception>
        /// <exception cref="ArgumentException">A key is not 32 bytes, a version is less than 1, or <paramref name="currentKeyVersion"/> is not present.</exception>
        public ProviderCredentialSealer(IReadOnlyDictionary<int, byte[]> keysByVersion, int currentKeyVersion)
        {
            ArgumentNullException.ThrowIfNull(keysByVersion);
            if (keysByVersion.Count < 1)
            {
                throw new ArgumentException("At least one master key is required.", nameof(keysByVersion));
            }

            Dictionary<int, byte[]> copy = new Dictionary<int, byte[]>();
            foreach (KeyValuePair<int, byte[]> pair in keysByVersion)
            {
                if (pair.Key < 1)
                {
                    throw new ArgumentException("Key versions must be at least 1.", nameof(keysByVersion));
                }

                if (pair.Value == null)
                {
                    throw new ArgumentException("A master key is null.", nameof(keysByVersion));
                }

                if (pair.Value.Length != AesGcm256.KeyLength)
                {
                    throw new ArgumentException("Each master key must be exactly 32 bytes.", nameof(keysByVersion));
                }

                copy.Add(pair.Key, Copy(pair.Value));
            }

            if (!copy.ContainsKey(currentKeyVersion))
            {
                throw new ArgumentException("The current key version is not present in the key set.", nameof(currentKeyVersion));
            }

            this.keysByVersion = new ReadOnlyDictionary<int, byte[]>(copy);
            this.currentKeyVersion = currentKeyVersion;
        }

        /// <summary>
        /// Opens a sealed credential set and returns its secrets.
        /// </summary>
        /// <param name="set">The credential set to open.</param>
        /// <returns>The opened secrets.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="set"/> is null.</exception>
        /// <exception cref="CredentialOpenException">The key version is unknown or the sealed value does not authenticate.</exception>
        public ProviderSecrets Open(ProviderCredentialSet set)
        {
            Dictionary<string, string> values = OpenValues(set);
            return new ProviderSecrets(values);
        }

        /// <summary>
        /// Reseals a credential set with the current key version. Returns the input unchanged when it is already current.
        /// </summary>
        /// <param name="set">The credential set to reseal.</param>
        /// <param name="nowUtc">The current UTC time used for <see cref="ProviderCredentialSet.RotatedAtUtc"/> when resealing occurs.</param>
        /// <returns>The resealed credential set, or the same instance when already current.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="set"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="nowUtc"/> is not UTC.</exception>
        /// <exception cref="CredentialOpenException">The existing set cannot be opened.</exception>
        public ProviderCredentialSet Reseal(ProviderCredentialSet set, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(set);
            if (nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The time must be UTC.", nameof(nowUtc));
            }

            if (set.KeyVersion == currentKeyVersion)
            {
                return set;
            }

            Dictionary<string, string> values = OpenValues(set);
            return SealInternal(set.Id, set.Provider, set.OwnerId, set.Mode, values, new Dictionary<string, string>(set.PublicSettings, StringComparer.Ordinal), set.CreatedAtUtc, nowUtc, set.Active);
        }

        /// <summary>
        /// Seals the given secret settings into a new credential set record.
        /// </summary>
        /// <param name="id">The stable identifier of the credential set.</param>
        /// <param name="provider">The payment provider.</param>
        /// <param name="ownerId">The owner (merchant or tenant) identifier.</param>
        /// <param name="mode">The mode (test or live).</param>
        /// <param name="secrets">The secret settings to seal; must be non-empty and contain no empty names or values.</param>
        /// <param name="publicSettings">The non-secret settings to store readable.</param>
        /// <param name="nowUtc">The current UTC time used as the creation time.</param>
        /// <returns>The sealed credential set.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A value is invalid or <paramref name="nowUtc"/> is not UTC.</exception>
        public ProviderCredentialSet Seal(
            string id,
            PaymentProvider provider,
            string ownerId,
            PaymentMode mode,
            IReadOnlyDictionary<string, string> secrets,
            IReadOnlyDictionary<string, string> publicSettings,
            DateTime nowUtc)
        {
            if (nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The time must be UTC.", nameof(nowUtc));
            }

            Dictionary<string, string> secretValues = ValidateSecrets(secrets);
            ArgumentNullException.ThrowIfNull(publicSettings);
            Dictionary<string, string> publicValues = new Dictionary<string, string>(publicSettings, StringComparer.Ordinal);
            return SealInternal(id, provider, ownerId, mode, secretValues, publicValues, nowUtc, null, true);
        }

        private static byte[] BuildAssociatedData(string id, PaymentProvider provider, string ownerId, PaymentMode mode, int keyVersion)
        {
            string value = id + "|" + provider.ToString() + "|" + ownerId + "|" + mode.ToString() + "|" + keyVersion.ToString(CultureInfo.InvariantCulture);
            return Encoding.UTF8.GetBytes(value);
        }

        private static byte[] Copy(byte[] value)
        {
            byte[] copy = new byte[value.Length];
            Buffer.BlockCopy(value, 0, copy, 0, value.Length);
            return copy;
        }

        private Dictionary<string, string> OpenValues(ProviderCredentialSet set)
        {
            ArgumentNullException.ThrowIfNull(set);

            byte[]? key;
            if (!keysByVersion.TryGetValue(set.KeyVersion, out key))
            {
                LogMessage.Error("Provider credentials failed to open: unknown key version. credentialId=" + set.Id + ProviderLogPrefix + set.Provider.ToString() + OwnerIdLogPrefix + set.OwnerId + KeyVersionLogPrefix + set.KeyVersion.ToString(CultureInfo.InvariantCulture) + ".");
                throw new CredentialOpenException(set.Id, set.Provider, set.OwnerId, set.KeyVersion);
            }

            int plaintextLength = set.SealedSecrets.Length - AesGcm256.TagLength;
            if (plaintextLength < 0)
            {
                LogMessage.Error("Provider credentials failed to open: sealed payload is too short. credentialId=" + set.Id + ProviderLogPrefix + set.Provider.ToString() + OwnerIdLogPrefix + set.OwnerId + KeyVersionLogPrefix + set.KeyVersion.ToString(CultureInfo.InvariantCulture) + ".");
                throw new CredentialOpenException(set.Id, set.Provider, set.OwnerId, set.KeyVersion);
            }

            byte[] plaintext = new byte[plaintextLength];
            try
            {
                byte[] aad = BuildAssociatedData(set.Id, set.Provider, set.OwnerId, set.Mode, set.KeyVersion);
                bool opened = AesGcm256.TryOpen(key, set.Nonce, set.SealedSecrets, aad, plaintext);
                if (!opened)
                {
                    LogMessage.Error("Provider credentials failed to open. credentialId=" + set.Id + ProviderLogPrefix + set.Provider.ToString() + OwnerIdLogPrefix + set.OwnerId + KeyVersionLogPrefix + set.KeyVersion.ToString(CultureInfo.InvariantCulture) + ".");
                    throw new CredentialOpenException(set.Id, set.Provider, set.OwnerId, set.KeyVersion);
                }

                Dictionary<string, string>? values = JsonSerializer.Deserialize<Dictionary<string, string>>(plaintext);
                if (values == null)
                {
                    LogMessage.Error("Provider credentials failed to open: secret payload was empty. credentialId=" + set.Id + ProviderLogPrefix + set.Provider.ToString() + OwnerIdLogPrefix + set.OwnerId + KeyVersionLogPrefix + set.KeyVersion.ToString(CultureInfo.InvariantCulture) + ".");
                    throw new CredentialOpenException(set.Id, set.Provider, set.OwnerId, set.KeyVersion);
                }

                return new Dictionary<string, string>(values, StringComparer.Ordinal);
            }
            catch (CredentialOpenException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogMessage.Error("Provider credentials failed to open. credentialId=" + set.Id + ProviderLogPrefix + set.Provider.ToString() + OwnerIdLogPrefix + set.OwnerId + KeyVersionLogPrefix + set.KeyVersion.ToString(CultureInfo.InvariantCulture) + ".", ex);
                throw new CredentialOpenException(set.Id, set.Provider, set.OwnerId, set.KeyVersion);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
#pragma warning restore AA0019

#pragma warning disable AA0019
        private ProviderCredentialSet SealInternal(
            string id,
            PaymentProvider provider,
            string ownerId,
            PaymentMode mode,
            Dictionary<string, string> secretValues,
            Dictionary<string, string> publicValues,
            DateTime createdAtUtc,
            DateTime? rotatedAtUtc,
            bool active)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The credential set id must not be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(ownerId))
            {
                throw new ArgumentException("The owner id must not be empty.", nameof(ownerId));
            }

            byte[] plaintext = SerializeSecrets(secretValues);
            byte[] nonce = new byte[AesGcm256.NonceLength];
            byte[] sealedPayload = new byte[plaintext.Length + AesGcm256.TagLength];
            try
            {
                RandomNumberGenerator.Fill(nonce);
                byte[] aad = BuildAssociatedData(id, provider, ownerId, mode, currentKeyVersion);
                byte[] key = keysByVersion[currentKeyVersion];
                AesGcm256.Seal(key, nonce, plaintext, aad, sealedPayload);
                return new ProviderCredentialSet(
                    id,
                    provider,
                    ownerId,
                    mode,
                    active,
                    currentKeyVersion,
                    nonce,
                    sealedPayload,
                    publicValues,
                    createdAtUtc,
                    rotatedAtUtc);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }

        private static byte[] SerializeSecrets(Dictionary<string, string> secretValues)
        {
            SortedDictionary<string, string> sorted = new SortedDictionary<string, string>(secretValues, StringComparer.Ordinal);
            return JsonSerializer.SerializeToUtf8Bytes(sorted);
        }

        private static Dictionary<string, string> ValidateSecrets(IReadOnlyDictionary<string, string> secrets)
        {
            ArgumentNullException.ThrowIfNull(secrets);
            if (secrets.Count < 1)
            {
                throw new ArgumentException("At least one secret is required.", nameof(secrets));
            }

            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in secrets)
            {
                if (string.IsNullOrEmpty(pair.Key))
                {
                    throw new ArgumentException("A secret name must not be empty.", nameof(secrets));
                }

                if (pair.Value == null)
                {
                    throw new ArgumentException("A secret value must not be null.", nameof(secrets));
                }

                if (pair.Value.Length == 0)
                {
                    throw new ArgumentException("A secret value must not be empty.", nameof(secrets));
                }

                copy.Add(pair.Key, pair.Value);
            }

            return copy;
        }
    }
}
