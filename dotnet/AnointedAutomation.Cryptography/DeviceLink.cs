// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Links a second device to an account from an existing device: the new device publishes a short lived request URI,
    /// the existing device seals the account grant to it, and both show the same six digit approval code for the user to
    /// confirm. The grant key comes from an ephemeral X25519 exchange, so the link does not reveal the account keys.
    /// </summary>
    public static class DeviceLink
    {
        /// <summary>
        /// The only format byte this library writes.
        /// </summary>
        public const byte Format = 0x01;

        private const int KeyLength = 32;
        private const int LinkNonceLength = 16;

        /// <summary>
        /// The largest grant <see cref="SealGrant"/> accepts.
        /// </summary>
        public const int MaximumGrantLength = 16384;

        /// <summary>
        /// The longest URI <see cref="TryParseUri"/> accepts.
        /// </summary>
        public const int MaximumUriLength = 512;

        private const int NonceLength = 12;

        /// <summary>
        /// The number of seconds a link request stays valid.
        /// </summary>
        public const int RequestLifetimeSeconds = 300;

        private static readonly byte[] CodeLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.DeviceLink.Code");
        private static readonly byte[] KeyLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.DeviceLink.Key");

        /// <summary>
        /// The URI scheme and prefix of a link request.
        /// </summary>
        public static readonly string UriPrefix =
            new System.Resources.ResourceManager("AnointedAutomation.Cryptography.DeviceLinkValues", typeof(DeviceLink).Assembly)
                .GetString(nameof(UriPrefix), System.Globalization.CultureInfo.InvariantCulture)
            ?? throw new System.Resources.MissingManifestResourceException(nameof(UriPrefix));

        /// <summary>
        /// Creates a link request with a fresh X25519 key pair and a random 16 byte link nonce. It expires after
        /// <see cref="RequestLifetimeSeconds"/> seconds.
        /// </summary>
        /// <param name="newDeviceId">The new device identifier, 1 to 128 printable ASCII bytes.</param>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <returns>The request, which owns a private key and must be disposed.</returns>
        /// <exception cref="ArgumentException">The device id is invalid.</exception>
        public static LinkRequest CreateRequest(string newDeviceId, long nowUnixSeconds)
        {
            if (!IdentityText.IsValidDeviceId(newDeviceId))
            {
                throw new ArgumentException("A link device id must be 1 to 128 printable ASCII bytes.", nameof(newDeviceId));
            }

            byte[] privateKey = SecretBuffer.Allocate(KeyLength);
            byte[] publicKey = new byte[KeyLength];
            byte[] linkNonce = new byte[LinkNonceLength];
            bool created = false;
            try
            {
                RandomNumberGenerator.Fill(privateKey);
                RandomNumberGenerator.Fill(linkNonce);
                X25519.PublicKeyFromPrivate(privateKey, publicKey);
                LinkRequest request = new LinkRequest(newDeviceId, privateKey, publicKey, linkNonce, nowUnixSeconds + RequestLifetimeSeconds);
                created = true;
                return request;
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
        /// Seals a grant for a new device with a fresh ephemeral X25519 key, and returns the six digit approval code
        /// both devices show.
        /// </summary>
        /// <param name="request">The public link request.</param>
        /// <param name="grant">The grant to seal, at most 16384 bytes.</param>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <param name="approvalCode">The six digit approval code.</param>
        /// <returns>The sealed grant: ephemeral public key, nonce, ciphertext and tag.</returns>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The grant is larger than 16384 bytes.</exception>
        /// <exception cref="ArgumentException">The request expired, or its public key is not usable.</exception>
        public static byte[] SealGrant(LinkRequestPublic request, ReadOnlySpan<byte> grant, long nowUnixSeconds, out string approvalCode)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            byte[] ephemeralPrivate = SecretBuffer.Allocate(KeyLength);
            byte[] ephemeralPublic = new byte[KeyLength];
            try
            {
                RandomNumberGenerator.Fill(ephemeralPrivate);
                X25519.PublicKeyFromPrivate(ephemeralPrivate, ephemeralPublic);
                return SealGrantWithKey(request, grant, nowUnixSeconds, ephemeralPrivate, ephemeralPublic, ReadOnlySpan<byte>.Empty, out approvalCode);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ephemeralPrivate);
            }
        }

        /// <summary>
        /// Encodes a link request as <c>anointedchat://link/</c> followed by unpadded base64url.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The URI.</returns>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        public static string ToUri(LinkRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            return ToUri(request.ToPublic());
        }

        /// <summary>
        /// Encodes the public half of a link request as <c>anointedchat://link/</c> followed by unpadded base64url.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The URI.</returns>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        public static string ToUri(LinkRequestPublic request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            byte[] deviceBytes = Encoding.ASCII.GetBytes(request.DeviceId);
            byte[] payload = new byte[1 + 1 + deviceBytes.Length + KeyLength + LinkNonceLength + 8];
            payload[0] = Format;
            payload[1] = (byte)deviceBytes.Length;
            deviceBytes.CopyTo(payload, 2);
            int offset = 2 + deviceBytes.Length;
            request.PublicKey.CopyTo(payload.AsSpan(offset, KeyLength));
            offset += KeyLength;
            request.LinkNonce.CopyTo(payload.AsSpan(offset, LinkNonceLength));
            offset += LinkNonceLength;
            BinaryPrimitives.WriteUInt64BigEndian(payload.AsSpan(offset, 8), (ulong)request.ExpiresAtUnixSeconds);
            return UriPrefix + Base64Url.EncodeToString(payload);
        }

        /// <summary>
        /// Opens a sealed grant on the new device and returns the approval code. Returns false when the request has
        /// expired, the sealed grant is malformed, or authentication fails; never throws on the bytes.
        /// </summary>
        /// <param name="request">The link request that created the URI.</param>
        /// <param name="sealedGrant">The sealed grant.</param>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <param name="grant">The grant, or an empty array on failure.</param>
        /// <param name="approvalCode">The six digit approval code, or an empty string on failure.</param>
        /// <returns>True when the grant authenticated.</returns>
        public static bool TryOpenGrant(LinkRequest request, ReadOnlySpan<byte> sealedGrant, long nowUnixSeconds, out byte[] grant, out string approvalCode)
        {
            grant = Array.Empty<byte>();
            approvalCode = string.Empty;
            if (request == null)
            {
                return false;
            }

            request.ThrowIfDisposed();
            if (nowUnixSeconds > request.ExpiresAtUnixSeconds)
            {
                return false;
            }

            int overhead = KeyLength + NonceLength + AesGcm256.TagLength;
            if (sealedGrant.Length < overhead)
            {
                return false;
            }

            int grantLength = sealedGrant.Length - overhead;
            byte[] sharedSecret = SecretBuffer.Allocate(KeyLength);
            byte[] key = SecretBuffer.Allocate(KeyLength);
            byte[] plaintext = SecretBuffer.Allocate(grantLength);
            byte[] info = BuildInfo(KeyLabel, request.DeviceId);
            byte[] deviceBytes = Encoding.ASCII.GetBytes(request.DeviceId);
            byte[] aad = new byte[LinkNonceLength + deviceBytes.Length];
            bool opened = false;
            try
            {
                if (!X25519.TryAgree(request.PrivateKeySpan, sealedGrant.Slice(0, KeyLength), sharedSecret))
                {
                    return false;
                }

                Hkdf.DeriveSha256(sharedSecret, request.LinkNonceSpan, info, key);
                request.LinkNonce.CopyTo(aad, 0);
                deviceBytes.CopyTo(aad, LinkNonceLength);
                ReadOnlySpan<byte> nonce = sealedGrant.Slice(KeyLength, NonceLength);
                if (!AesGcm256.TryOpen(key, nonce, sealedGrant.Slice(KeyLength + NonceLength), aad, plaintext))
                {
                    return false;
                }

                approvalCode = ApprovalCode(sharedSecret, request.LinkNonceSpan);
                grant = plaintext;
                opened = true;
                return true;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(sharedSecret);
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(info);
                CryptographicOperations.ZeroMemory(deviceBytes);
                CryptographicOperations.ZeroMemory(aad);
                if (!opened)
                {
                    CryptographicOperations.ZeroMemory(plaintext);
                }
            }
        }

        /// <summary>
        /// Parses a link request URI. Returns false for another scheme, a wrong length, non-canonical base64url or an
        /// invalid field, and never throws on the text.
        /// </summary>
        /// <param name="uri">The URI text.</param>
        /// <param name="request">The parsed public request, or null.</param>
        /// <returns>True when the URI is a valid link request.</returns>
        public static bool TryParseUri(string? uri, out LinkRequestPublic? request)
        {
            request = null;
            if (uri == null || uri.Length > MaximumUriLength || !uri.StartsWith(UriPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            ReadOnlySpan<char> payloadText = uri.AsSpan(UriPrefix.Length);
            if (payloadText.Length == 0 || !Base64Url.IsValid(payloadText))
            {
                return false;
            }

            byte[] decoded = new byte[Base64Url.GetMaxDecodedLength(payloadText.Length)];
            if (!Base64Url.TryDecodeFromChars(payloadText, decoded, out int decodedLength))
            {
                return false;
            }

            byte[] payload = decoded.AsSpan(0, decodedLength).ToArray();

            if (!string.Equals(Base64Url.EncodeToString(payload), payloadText.ToString(), StringComparison.Ordinal))
            {
                return false;
            }

            return TryReadPayload(payload, out request);
        }

        /// <summary>
        /// Creates a link request from fixed key material, so a vector can reproduce the URI.
        /// </summary>
        internal static LinkRequest CreateRequestWithKey(string newDeviceId, long nowUnixSeconds, ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> linkNonce)
        {
            if (!IdentityText.IsValidDeviceId(newDeviceId))
            {
                throw new ArgumentException("A link device id must be 1 to 128 printable ASCII bytes.", nameof(newDeviceId));
            }

            if (privateKey.Length != KeyLength || linkNonce.Length != LinkNonceLength)
            {
                throw new ArgumentException("A link request needs a 32 byte private key and a 16 byte nonce.");
            }

            byte[] privateKeyCopy = SecretBuffer.Allocate(KeyLength);
            privateKey.CopyTo(privateKeyCopy);
            byte[] publicKey = new byte[KeyLength];
            X25519.PublicKeyFromPrivate(privateKeyCopy, publicKey);
            return new LinkRequest(newDeviceId, privateKeyCopy, publicKey, linkNonce.ToArray(), nowUnixSeconds + RequestLifetimeSeconds);
        }

        /// <summary>
        /// Seals a grant with fixed ephemeral key material, so a vector can reproduce the bytes.
        /// </summary>
        internal static byte[] SealGrantWithKey(LinkRequestPublic request, ReadOnlySpan<byte> grant, long nowUnixSeconds, ReadOnlySpan<byte> ephemeralPrivate, ReadOnlySpan<byte> ephemeralPublic, ReadOnlySpan<byte> nonce, out string approvalCode)
        {
            approvalCode = string.Empty;
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (grant.Length > MaximumGrantLength)
            {
                throw new ArgumentOutOfRangeException(nameof(grant), "A device link grant is at most " + MaximumGrantLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes.");
            }

            if (nowUnixSeconds > request.ExpiresAtUnixSeconds)
            {
                throw new ArgumentException("The device link request expired.", nameof(nowUnixSeconds));
            }

            if (ephemeralPrivate.Length != KeyLength || ephemeralPublic.Length != KeyLength)
            {
                throw new ArgumentException("A link grant needs a 32 byte ephemeral key pair.");
            }

            Span<byte> nonceBytes = stackalloc byte[NonceLength];
            if (nonce.Length == 0)
            {
                RandomNumberGenerator.Fill(nonceBytes);
            }
            else if (nonce.Length == NonceLength)
            {
                nonce.CopyTo(nonceBytes);
            }
            else
            {
                throw new ArgumentException("A link grant nonce must be 12 bytes.", nameof(nonce));
            }

            byte[] sharedSecret = SecretBuffer.Allocate(KeyLength);
            byte[] key = SecretBuffer.Allocate(KeyLength);
            byte[] signatureInfo = BuildInfo(KeyLabel, request.DeviceId);
            byte[] deviceBytes = Encoding.ASCII.GetBytes(request.DeviceId);
            byte[] aad = new byte[LinkNonceLength + deviceBytes.Length];
            try
            {
                if (!X25519.TryAgree(ephemeralPrivate, request.PublicKeySpan, sharedSecret))
                {
                    throw new ArgumentException("The link request public key is not usable.", nameof(request));
                }

                Hkdf.DeriveSha256(sharedSecret, request.LinkNonceSpan, signatureInfo, key);
                request.LinkNonce.CopyTo(aad, 0);
                deviceBytes.CopyTo(aad, LinkNonceLength);
                byte[] sealedGrant = GC.AllocateUninitializedArray<byte>(KeyLength + NonceLength + grant.Length + AesGcm256.TagLength, pinned: true);
                bool sealedOk = false;
                try
                {
                    ephemeralPublic.CopyTo(sealedGrant.AsSpan(0, KeyLength));
                    nonceBytes.CopyTo(sealedGrant.AsSpan(KeyLength, NonceLength));
                    AesGcm256.Seal(key, nonceBytes, grant, aad, sealedGrant.AsSpan(KeyLength + NonceLength, grant.Length + AesGcm256.TagLength));
                    approvalCode = ApprovalCode(sharedSecret, request.LinkNonceSpan);
                    sealedOk = true;
                    return sealedGrant;
                }
                finally
                {
                    if (!sealedOk)
                    {
                        CryptographicOperations.ZeroMemory(sealedGrant);
                    }
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(sharedSecret);
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(signatureInfo);
                CryptographicOperations.ZeroMemory(deviceBytes);
                CryptographicOperations.ZeroMemory(aad);
            }
        }

        private static string ApprovalCode(ReadOnlySpan<byte> sharedSecret, ReadOnlySpan<byte> linkNonce)
        {
            byte[] info = new byte[CodeLabel.Length + 1];
            CodeLabel.CopyTo(info, 0);
            info[CodeLabel.Length] = 0;
            Span<byte> material = stackalloc byte[4];
            try
            {
                Hkdf.DeriveSha256(sharedSecret, linkNonce, info, material);
                uint value = BinaryPrimitives.ReadUInt32BigEndian(material);
                return (value % 1000000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(info);
                CryptographicOperations.ZeroMemory(material);
            }
        }

        private static byte[] BuildInfo(byte[] label, string deviceId)
        {
            byte[] deviceBytes = Encoding.ASCII.GetBytes(deviceId);
            byte[] info = new byte[label.Length + 1 + deviceBytes.Length];
            label.CopyTo(info, 0);
            info[label.Length] = 0;
            deviceBytes.CopyTo(info, label.Length + 1);
            return info;
        }

        private static bool IsDeviceIdText(byte[] payload, int offset, int deviceIdLength)
        {
            for (int index = 0; index < deviceIdLength; index++)
            {
                byte character = payload[offset + index];
                if (character < 0x21 || character > 0x7e)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool TryReadPayload(byte[] payload, out LinkRequestPublic? request)
        {
            request = null;
            if (payload.Length < 1 + 1 + 1 + KeyLength + LinkNonceLength + 8 || payload[0] != Format)
            {
                return false;
            }

            int deviceIdLength = payload[1];
            if (deviceIdLength < 1 || deviceIdLength > IdentityText.MaximumDeviceIdLength)
            {
                return false;
            }

            int offset = 2;
            if (payload.Length - offset < deviceIdLength + KeyLength + LinkNonceLength + 8)
            {
                return false;
            }

            if (!IsDeviceIdText(payload, offset, deviceIdLength))
            {
                return false;
            }

            string deviceId = Encoding.ASCII.GetString(payload, offset, deviceIdLength);
            offset += deviceIdLength;
            byte[] publicKey = payload.AsSpan(offset, KeyLength).ToArray();
            offset += KeyLength;
            byte[] linkNonce = payload.AsSpan(offset, LinkNonceLength).ToArray();
            offset += LinkNonceLength;
            if (payload.Length != offset + 8)
            {
                return false;
            }

            long expiresAt = (long)BinaryPrimitives.ReadUInt64BigEndian(payload.AsSpan(offset, 8));
            if (expiresAt < 0)
            {
                return false;
            }

            request = new LinkRequestPublic(deviceId, publicKey, linkNonce, expiresAt);
            return true;
        }
    }
}
