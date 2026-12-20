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
    /// The long-term Ed25519 identity of a device: a 32 byte seed and its public key. The seed is zeroed by
    /// <see cref="Dispose"/>.
    /// </summary>
    public sealed class IdentityKeys : IDisposable
    {
        private readonly byte[] publicKey;
        private readonly byte[] seed;
        private bool disposed;

        private IdentityKeys(byte[] seed, byte[] publicKey)
        {
            this.seed = seed;
            this.publicKey = publicKey;
        }

        /// <summary>
        /// Gets the 32 byte Ed25519 public key of this identity.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }

        /// <summary>
        /// Zeroes the seed. The public key stays readable.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(seed);
            disposed = true;
        }

        /// <summary>
        /// Creates an identity from a seed.
        /// </summary>
        /// <param name="seed">The 32 byte seed.</param>
        /// <returns>The identity.</returns>
        /// <exception cref="ArgumentException">The seed is not 32 bytes long.</exception>
        public static IdentityKeys FromSeed(ReadOnlySpan<byte> seed)
        {
            if (seed.Length != Ed25519.SeedLength)
            {
                throw new ArgumentException("An identity seed must be " + Ed25519.SeedLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(seed));
            }

            byte[] seedCopy = SecretBuffer.Allocate(Ed25519.SeedLength);
            seed.CopyTo(seedCopy);
            byte[] publicKey = new byte[Ed25519.PublicKeyLength];
            Ed25519.PublicKeyFromSeed(seedCopy, publicKey);
            return new IdentityKeys(seedCopy, publicKey);
        }

        /// <summary>
        /// Creates an identity from a fresh random seed.
        /// </summary>
        /// <returns>The new identity.</returns>
        public static IdentityKeys Generate()
        {
            byte[] seed = GC.AllocateUninitializedArray<byte>(Ed25519.SeedLength, pinned: true);
            RandomNumberGenerator.Fill(seed);
            return FromSeed(seed);
        }

        /// <summary>
        /// Signs a message with this identity.
        /// </summary>
        /// <param name="message">The message to sign.</param>
        /// <param name="signature">The destination for the 64 byte signature.</param>
        /// <exception cref="ObjectDisposedException">The identity has been disposed.</exception>
        /// <exception cref="ArgumentException">The signature span is not 64 bytes long.</exception>
        public void Sign(ReadOnlySpan<byte> message, Span<byte> signature)
        {
            ThrowIfDisposed();
            Ed25519.Sign(seed, message, signature);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(IdentityKeys));
            }
        }
    }

    /// <summary>
    /// A signed X25519 prekey: its identifier, public key, the identity signature over the signed prekey message, and
    /// the private key, which <see cref="Dispose"/> zeroes.
    /// </summary>
    public sealed class SignedPrekey : IDisposable
    {
        private readonly byte[] privateKey;
        private readonly byte[] publicKey;
        private readonly byte[] signature;
        private bool disposed;

        private SignedPrekey(uint id, byte[] privateKey, byte[] publicKey, byte[] signature)
        {
            Id = id;
            this.privateKey = privateKey;
            this.publicKey = publicKey;
            this.signature = signature;
        }

        /// <summary>
        /// Gets the prekey identifier.
        /// </summary>
        public uint Id { get; }

        /// <summary>
        /// Gets the 32 byte X25519 public key.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }

        /// <summary>
        /// Gets the 64 byte identity signature over the signed prekey message.
        /// </summary>
        public ReadOnlySpan<byte> Signature
        {
            get
            {
                return signature;
            }
        }

        /// <summary>
        /// Creates a signed prekey with a fresh random X25519 private key, signed by the identity.
        /// </summary>
        /// <param name="identity">The identity that signs the prekey.</param>
        /// <param name="id">The prekey identifier.</param>
        /// <returns>The signed prekey.</returns>
        /// <exception cref="ArgumentNullException">The identity is null.</exception>
        public static SignedPrekey Create(IdentityKeys identity, uint id)
        {
            ArgumentNullException.ThrowIfNull(identity);
            byte[] privateKey = GC.AllocateUninitializedArray<byte>(X25519.KeyLength, pinned: true);
            byte[] publicKey = new byte[X25519.KeyLength];
            byte[] signature = new byte[Ed25519.SignatureLength];
            bool created = false;
            try
            {
                RandomNumberGenerator.Fill(privateKey);
                X25519.PublicKeyFromPrivate(privateKey, publicKey);
                Span<byte> message = stackalloc byte[SignedPrekeyMessage.Length];
                BuildSignedPrekeyMessage(id, publicKey, message);
                identity.Sign(message, signature);
                SignedPrekey prekey = new SignedPrekey(id, privateKey, publicKey, signature);
                created = true;
                return prekey;
            }
            finally
            {
                if (!created)
                {
                    CryptographicOperations.ZeroMemory(privateKey);
                }
            }
        }

        /// <summary>
        /// Zeroes the private key.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(privateKey);
            disposed = true;
        }

        /// <summary>
        /// Builds the byte string that a signed prekey signature covers: the label, a zero byte, the big-endian
        /// identifier and the prekey public key.
        /// </summary>
        /// <param name="id">The prekey identifier.</param>
        /// <param name="prekeyPublicKey">The prekey public key.</param>
        /// <param name="message">The destination, <see cref="SignedPrekeyMessage.Length"/> bytes long.</param>
        internal static void BuildSignedPrekeyMessage(uint id, ReadOnlySpan<byte> prekeyPublicKey, Span<byte> message)
        {
            ReadOnlySpan<byte> label = SignedPrekeyMessage.Label;
            label.CopyTo(message);
            message[label.Length] = 0;
            BinaryPrimitives.WriteUInt32BigEndian(message.Slice(label.Length + 1), id);
            prekeyPublicKey.CopyTo(message.Slice(label.Length + 5));
        }
    }

    /// <summary>
    /// The byte layout of the signed prekey signature message, so the writer and the verifier share one definition.
    /// </summary>
    internal static class SignedPrekeyMessage
    {
        internal static readonly byte[] Label = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.SignedPrekey");

        internal static int Length
        {
            get
            {
                return Label.Length + 1 + 4 + X25519.KeyLength;
            }
        }
    }

    /// <summary>
    /// A one-time X25519 prekey: its identifier, public key and private key, which <see cref="Dispose"/> zeroes.
    /// </summary>
    public sealed class OneTimePrekey : IDisposable
    {
        private readonly byte[] privateKey;
        private readonly byte[] publicKey;
        private bool disposed;

        private OneTimePrekey(uint id, byte[] privateKey, byte[] publicKey)
        {
            Id = id;
            this.privateKey = privateKey;
            this.publicKey = publicKey;
        }

        /// <summary>
        /// Gets the prekey identifier.
        /// </summary>
        public uint Id { get; }

        /// <summary>
        /// Gets the 32 byte X25519 public key.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }

        /// <summary>
        /// Creates a one-time prekey with a fresh random X25519 private key.
        /// </summary>
        /// <param name="id">The prekey identifier.</param>
        /// <returns>The one-time prekey.</returns>
        public static OneTimePrekey Create(uint id)
        {
            byte[] privateKey = GC.AllocateUninitializedArray<byte>(X25519.KeyLength, pinned: true);
            byte[] publicKey = new byte[X25519.KeyLength];
            bool created = false;
            try
            {
                RandomNumberGenerator.Fill(privateKey);
                X25519.PublicKeyFromPrivate(privateKey, publicKey);
                OneTimePrekey prekey = new OneTimePrekey(id, privateKey, publicKey);
                created = true;
                return prekey;
            }
            finally
            {
                if (!created)
                {
                    CryptographicOperations.ZeroMemory(privateKey);
                }
            }
        }

        /// <summary>
        /// Zeroes the private key.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(privateKey);
            disposed = true;
        }
    }

    /// <summary>
    /// The public half of a one-time prekey as it appears in a key bundle.
    /// </summary>
    public sealed class OneTimePrekeyPublic
    {
        private readonly byte[] publicKey;

        internal OneTimePrekeyPublic(uint id, ReadOnlySpan<byte> publicKey)
        {
            Id = id;
            this.publicKey = publicKey.ToArray();
        }

        /// <summary>
        /// Gets the prekey identifier.
        /// </summary>
        public uint Id { get; }

        /// <summary>
        /// Gets the 32 byte X25519 public key.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }
    }

    /// <summary>
    /// The public identity, signed prekey and one-time prekeys that a device publishes so other devices can write to
    /// it. It holds no private key.
    /// </summary>
    public sealed class KeyBundle
    {
        internal KeyBundle(byte[] identityPublicKey, uint registrationId, uint signedPrekeyId, byte[] signedPrekeyPublic, byte[] signedPrekeySignature, IReadOnlyList<OneTimePrekeyPublic> oneTimePrekeys)
        {
            IdentityPublicKey = identityPublicKey;
            RegistrationId = registrationId;
            SignedPrekeyId = signedPrekeyId;
            SignedPrekeyPublic = signedPrekeyPublic;
            SignedPrekeySignature = signedPrekeySignature;
            OneTimePrekeys = oneTimePrekeys;
        }

        /// <summary>
        /// Gets the 32 byte Ed25519 identity public key.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ReadOnlyMemory<byte> IdentityPublicKey { get; }

        /// <summary>
        /// Gets the published one-time prekeys.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<OneTimePrekeyPublic> OneTimePrekeys { get; }

        /// <summary>
        /// Gets the registration identifier of the device.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public uint RegistrationId { get; }

        /// <summary>
        /// Gets the identifier of the signed prekey.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public uint SignedPrekeyId { get; }

        /// <summary>
        /// Gets the 32 byte X25519 signed prekey public key.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ReadOnlyMemory<byte> SignedPrekeyPublic { get; }

        /// <summary>
        /// Gets the 64 byte identity signature over the signed prekey.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> SignedPrekeySignature { get; }
    }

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

    /// <summary>
    /// The rules shared by device identifiers and the UTF-8 identifiers of the envelope.
    /// </summary>
    internal static class IdentityText
    {
        internal const int MaximumDeviceIdLength = 128;

        internal static bool IsValidDeviceId(string deviceId)
        {
            if (deviceId == null || deviceId.Length < 1 || deviceId.Length > MaximumDeviceIdLength)
            {
                return false;
            }

            for (int index = 0; index < deviceId.Length; index++)
            {
                if (deviceId[index] < 0x21 || deviceId[index] > 0x7e)
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool TryEncode(string value, int minimumLength, int maximumLength, Span<byte> destination, out int written)
        {
            written = 0;
            if (value == null)
            {
                return minimumLength == 0;
            }

            // Strict conversion without exceptions: unpaired surrogates report InvalidData, and a value longer than the
            // allowed length reports DestinationTooSmall, so a rejected value never reaches a catch.
            int capacity = Math.Min(maximumLength, destination.Length);
            OperationStatus status = Utf8.FromUtf16(value, destination.Slice(0, capacity), out int charsRead, out int bytesWritten, replaceInvalidSequences: false, isFinalBlock: true);
            if (status != OperationStatus.Done || bytesWritten < minimumLength)
            {
                destination.Slice(0, bytesWritten).Clear();
                return false;
            }

            written = bytesWritten;
            return true;
        }

        internal static bool TryEncodeDeviceId(string deviceId, Span<byte> destination, out int written)
        {
            written = 0;
            if (!IsValidDeviceId(deviceId) || deviceId.Length > destination.Length)
            {
                return false;
            }

            for (int index = 0; index < deviceId.Length; index++)
            {
                destination[index] = (byte)deviceId[index];
            }

            written = deviceId.Length;
            return true;
        }
    }
}
