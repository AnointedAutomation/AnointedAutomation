// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// Creates key bundles and verifies the identity signature on a signed prekey.
    /// </summary>
    public static class KeyBundles
    {
        /// <summary>
        /// The number of one-time prekeys a bundle holds when the caller does not choose a count.
        /// </summary>
        public const int DefaultOneTimePrekeyCount = 100;

        private const int MaximumOneTimePrekeyCount = 4096;

        /// <summary>
        /// The number of seconds on either side of now that a device registration proof is accepted.
        /// </summary>
        public const int RegisterProofWindowSeconds = 300;

        /// <summary>
        /// Generates a signed prekey and the requested one-time prekeys, and returns their public halves as a bundle.
        /// </summary>
        /// <param name="identity">The identity that signs the signed prekey.</param>
        /// <param name="oneTimePrekeyCount">The number of one-time prekeys to generate.</param>
        /// <returns>The public bundle.</returns>
        /// <exception cref="ArgumentNullException">The identity is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative or above 4096.</exception>
        public static KeyBundle GenerateBundle(IdentityKeys identity, int oneTimePrekeyCount)
        {
            ArgumentNullException.ThrowIfNull(identity);
            if (oneTimePrekeyCount < 0 || oneTimePrekeyCount > MaximumOneTimePrekeyCount)
            {
                throw new ArgumentOutOfRangeException(nameof(oneTimePrekeyCount), "A bundle holds between 0 and " + MaximumOneTimePrekeyCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " one-time prekeys.");
            }

            uint registrationId = (uint)RandomNumberGenerator.GetInt32(1, 16384);
            byte[] identityPublicKey = identity.PublicKey.ToArray();
            using SignedPrekey signedPrekey = SignedPrekey.Create(identity, 1);
            List<OneTimePrekeyPublic> published = new List<OneTimePrekeyPublic>(oneTimePrekeyCount);
            for (int index = 0; index < oneTimePrekeyCount; index++)
            {
                using OneTimePrekey prekey = OneTimePrekey.Create((uint)(index + 1));
                published.Add(new OneTimePrekeyPublic(prekey.Id, prekey.PublicKey));
            }

            return new KeyBundle(
                identityPublicKey,
                registrationId,
                signedPrekey.Id,
                signedPrekey.PublicKey.ToArray(),
                signedPrekey.Signature.ToArray(),
                published);
        }

        /// <summary>
        /// Verifies the identity signature on a signed prekey.
        /// </summary>
        /// <param name="identityPublicKey">The 32 byte identity public key.</param>
        /// <param name="prekeyId">The prekey identifier.</param>
        /// <param name="prekeyPublicKey">The 32 byte prekey public key.</param>
        /// <param name="signature">The 64 byte signature.</param>
        /// <returns>True only when the signature is valid.</returns>
        public static bool VerifySignedPrekey(ReadOnlySpan<byte> identityPublicKey, uint prekeyId, ReadOnlySpan<byte> prekeyPublicKey, ReadOnlySpan<byte> signature)
        {
            if (prekeyPublicKey.Length != X25519.KeyLength)
            {
                return false;
            }

            Span<byte> message = stackalloc byte[SignedPrekeyMessage.Length];
            SignedPrekey.BuildSignedPrekeyMessage(prekeyId, prekeyPublicKey, message);
            return Ed25519.VerifyStrict(identityPublicKey, message, signature);
        }
    }
}
