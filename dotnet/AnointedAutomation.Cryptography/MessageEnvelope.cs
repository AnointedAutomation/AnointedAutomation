// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The reason an envelope could not be encrypted or decrypted. <see cref="None"/> is the zero value.
    /// </summary>
    public enum EnvelopeError
    {
        /// <summary>No error.</summary>
        None = 0,
        /// <summary>The envelope is not a well formed envelope of this format.</summary>
        Malformed = 1,
        /// <summary>The format byte is not a format this library writes.</summary>
        UnsupportedFormat = 2,
        /// <summary>The envelope holds no entry for the requesting device.</summary>
        NoRecipientEntry = 3,
        /// <summary>An ephemeral or one-time public key has a low order point.</summary>
        LowOrderPoint = 4,
        /// <summary>A one-time prekey identifier is not in the caller's lookup.</summary>
        UnknownOneTimePrekey = 5,
        /// <summary>The wrapped content key did not authenticate.</summary>
        WrapAuthFailed = 6,
        /// <summary>The ciphertext did not authenticate.</summary>
        ContentAuthFailed = 7,
        /// <summary>The sender signature did not verify.</summary>
        SignatureInvalid = 8,
        /// <summary>Every recipient device was skipped, so the message has no receiver.</summary>
        NoValidRecipients = 9,
    }

    /// <summary>
    /// The exception thrown when an envelope cannot be encrypted or decrypted. The message names only the
    /// <see cref="Error"/> value.
    /// </summary>
    public sealed class EnvelopeException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EnvelopeException"/> class.
        /// </summary>
        /// <param name="error">The error value.</param>
        public EnvelopeException(EnvelopeError error)
            : base("The envelope could not be processed: " + error.ToString() + ".")
        {
            Error = error;
        }

        /// <summary>
        /// Gets the error value.
        /// </summary>
        public EnvelopeError Error { get; }
    }

    /// <summary>
    /// The sender of a message: their identity keys, user identifier and optional device identifier.
    /// </summary>
    public sealed class SenderIdentity
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SenderIdentity"/> class.
        /// </summary>
        /// <param name="identity">The sender's identity keys.</param>
        /// <param name="userId">The sender's user identifier, 1 to 255 UTF-8 bytes.</param>
        /// <param name="deviceId">The sender's device identifier, or null.</param>
        public SenderIdentity(IdentityKeys identity, string userId, string? deviceId)
        {
            Identity = identity;
            UserId = userId;
            DeviceId = deviceId;
        }

        /// <summary>
        /// Gets the sender's device identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? DeviceId { get; }

        /// <summary>
        /// Gets the sender's identity keys.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IdentityKeys Identity { get; }

        /// <summary>
        /// Gets the sender's user identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string UserId { get; }
    }

    /// <summary>
    /// One recipient device: its identifier, identity public key, signed prekey and optional one-time prekey.
    /// </summary>
    public sealed class RecipientDevice
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RecipientDevice"/> class.
        /// </summary>
        /// <param name="deviceId">The device identifier, 1 to 128 printable ASCII bytes.</param>
        /// <param name="identityPublicKey">The 32 byte identity public key.</param>
        /// <param name="signedPrekeyId">The signed prekey identifier.</param>
        /// <param name="signedPrekeyPublic">The 32 byte signed prekey public key.</param>
        /// <param name="signedPrekeySignature">The 64 byte identity signature over the signed prekey.</param>
        /// <param name="oneTimePrekeyId">The one-time prekey identifier, or null.</param>
        /// <param name="oneTimePrekeyPublic">The 32 byte one-time prekey public key, or null.</param>
        public RecipientDevice(string deviceId, byte[] identityPublicKey, uint signedPrekeyId, byte[] signedPrekeyPublic, byte[] signedPrekeySignature, uint? oneTimePrekeyId, byte[]? oneTimePrekeyPublic)
        {
            DeviceId = deviceId;
            IdentityPublicKey = identityPublicKey;
            SignedPrekeyId = signedPrekeyId;
            SignedPrekeyPublic = signedPrekeyPublic;
            SignedPrekeySignature = signedPrekeySignature;
            OneTimePrekeyId = oneTimePrekeyId;
            OneTimePrekeyPublic = oneTimePrekeyPublic;
        }

        /// <summary>
        /// Gets the device identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string DeviceId { get; }

        /// <summary>
        /// Gets the 32 byte identity public key.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public byte[] IdentityPublicKey { get; }

        /// <summary>
        /// Gets the one-time prekey identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public uint? OneTimePrekeyId { get; }

        /// <summary>
        /// Gets the 32 byte one-time prekey public key, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public byte[]? OneTimePrekeyPublic { get; }

        /// <summary>
        /// Gets the signed prekey identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public uint SignedPrekeyId { get; }

        /// <summary>
        /// Gets the 32 byte signed prekey public key.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public byte[] SignedPrekeyPublic { get; }

        /// <summary>
        /// Gets the 64 byte identity signature over the signed prekey.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public byte[] SignedPrekeySignature { get; }
    }

    /// <summary>
    /// The result of encrypting for a set of devices: the envelope bytes and the devices that were wrapped or skipped.
    /// </summary>
    public sealed class EncryptedEnvelope
    {
        internal EncryptedEnvelope(byte[] bytes, IReadOnlyList<string> wrappedDeviceIds, IReadOnlyList<string> skippedDeviceIds)
        {
            Bytes = bytes;
            WrappedDeviceIds = wrappedDeviceIds;
            SkippedDeviceIds = skippedDeviceIds;
        }

        /// <summary>
        /// Gets the envelope bytes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public byte[] Bytes { get; }

        /// <summary>
        /// Gets the identifiers of the devices that were skipped.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> SkippedDeviceIds { get; }

        /// <summary>
        /// Gets the identifiers of the devices whose key was wrapped.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> WrappedDeviceIds { get; }
    }

    /// <summary>
    /// The result of decrypting an envelope: the authenticated sender and the message content.
    /// </summary>
    public sealed class DecryptedEnvelope
    {
        internal DecryptedEnvelope(byte[] senderIdentityKey, string senderUserId, string? senderDeviceId, string? conversationId, byte[] content)
        {
            SenderIdentityKey = senderIdentityKey;
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            ConversationId = conversationId;
            Content = content;
        }

        /// <summary>
        /// Gets the message content.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public byte[] Content { get; }

        /// <summary>
        /// Gets the conversation identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ConversationId { get; }

        /// <summary>
        /// Gets the sender's device identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? SenderDeviceId { get; }

        /// <summary>
        /// Gets the 32 byte Ed25519 identity public key of the sender.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public byte[] SenderIdentityKey { get; }

        /// <summary>
        /// Gets the sender's user identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SenderUserId { get; }
    }

    /// <summary>
    /// The fixed randomness of an encryption, used by tests and the vector generator to reproduce an envelope byte
    /// for byte.
    /// </summary>
    internal sealed record EncryptRandomness(byte[] EphemeralPrivateKey, byte[] ContentKey, byte[] ContentNonce, IReadOnlyList<byte[]> WrapNonces);

    /// <summary>
    /// Encrypts one message for a set of recipient devices and decrypts it as one of them: an ephemeral X25519 key,
    /// a per-message content key wrapped for every device, one AES-256-GCM ciphertext and an Ed25519 signature.
    /// </summary>
    public static class MessageEnvelope
    {
        private const int ContentKeyLength = AesGcm256.KeyLength;
        private const int EphemeralKeyLength = X25519.KeyLength;
        private const byte Format = 0x01;
        private const int IdentityKeyLength = Ed25519.PublicKeyLength;
        private const int MaxCiphertextLength = MaxWrapperBytes + TagLength;

        /// <summary>
        /// The largest message content, in bytes.
        /// </summary>
        public const int MaxContentBytes = 1048576;

        /// <summary>
        /// The largest number of recipient devices in one envelope.
        /// </summary>
        public const int MaxRecipients = 64;

        private const int MaxWrapperBytes = IdentityKeyLength + 1 + 255 + 1 + IdentityText.MaximumDeviceIdLength + 1 + 255 + 4 + MaxContentBytes;
        private const int NonceLength = AesGcm256.NonceLength;
        private const byte OneTimePrekeyFlag = 0x01;
        private const int SignatureLength = Ed25519.SignatureLength;
        private const int TagLength = AesGcm256.TagLength;
        private const int WrappedKeyLength = ContentKeyLength + TagLength;

        private static readonly byte[] SignatureLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Envelope.Signature");
        private static readonly byte[] WrapKeyLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Envelope.WrapKey");

        /// <summary>
        /// Decrypts an envelope as one device and authenticates the sender.
        /// </summary>
        /// <param name="envelope">The envelope bytes.</param>
        /// <param name="myDeviceId">The identifier of the decrypting device.</param>
        /// <param name="signedPrekeyPrivate">The 32 byte private key of the device's signed prekey.</param>
        /// <param name="oneTimePrekeyLookup">Returns the private key for a one-time prekey identifier, or null.</param>
        /// <returns>The sender and the content.</returns>
        /// <exception cref="ArgumentNullException">The lookup is null.</exception>
        /// <exception cref="EnvelopeException">The envelope is malformed, meant for another device, or fails authentication.</exception>
        public static DecryptedEnvelope Decrypt(ReadOnlySpan<byte> envelope, string myDeviceId, ReadOnlySpan<byte> signedPrekeyPrivate, Func<uint, byte[]?> oneTimePrekeyLookup)
        {
            ArgumentNullException.ThrowIfNull(oneTimePrekeyLookup);
            if (signedPrekeyPrivate.Length != EphemeralKeyLength)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            if (envelope.Length < 1 + EphemeralKeyLength + NonceLength + 2 + 1 + 1 + 1 + NonceLength + WrappedKeyLength + 4 + TagLength + SignatureLength)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            int offset = 0;
            (byte[] ephemeralPublic, byte[] contentNonce, int recipientCount) = ReadHeader(envelope, ref offset);

            (bool hasOneTime, uint oneTimeId, byte[] wrapNonce, byte[] wrappedKey, string? deviceId) = ReadRecipient(envelope, ref offset, recipientCount, myDeviceId);

            int ciphertextLength = ReadCiphertextLength(envelope, ref offset);

            ReadOnlySpan<byte> header = envelope.Slice(0, offset - 4);
            ReadOnlySpan<byte> ciphertext = envelope.Slice(offset, ciphertextLength);
            ReadOnlySpan<byte> signature = envelope.Slice(offset + ciphertextLength, SignatureLength);
            byte[] ikm = SecretBuffer.Allocate(hasOneTime ? 64 : 32);
            byte[] wrapKey = SecretBuffer.Allocate(ContentKeyLength);
            byte[] contentKey = SecretBuffer.Allocate(ContentKeyLength);
            byte[] wrapper = SecretBuffer.Allocate(ciphertextLength - TagLength);
            try
            {
                AgreeKeys(signedPrekeyPrivate, ephemeralPublic, ikm, oneTimeId, hasOneTime, oneTimePrekeyLookup);

                Span<byte> info = stackalloc byte[WrapKeyLabel.Length + 1 + EphemeralKeyLength + 1 + IdentityText.MaximumDeviceIdLength + 1 + 4];
                WrapKeyLabel.CopyTo(info);
                int infoOffset = WrapKeyLabel.Length;
                info[infoOffset] = 0;
                infoOffset++;
                ephemeralPublic.CopyTo(info.Slice(infoOffset));
                infoOffset += EphemeralKeyLength;
                ReadOnlySpan<byte> deviceBytes = Encoding.ASCII.GetBytes(deviceId!);
                info[infoOffset] = (byte)deviceBytes.Length;
                infoOffset++;
                deviceBytes.CopyTo(info.Slice(infoOffset));
                infoOffset += deviceBytes.Length;
                info[infoOffset] = hasOneTime ? OneTimePrekeyFlag : (byte)0;
                infoOffset++;
                if (hasOneTime)
                {
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(info.Slice(infoOffset), oneTimeId);
                    infoOffset += 4;
                }

                Hkdf.DeriveSha256(ikm, ReadOnlySpan<byte>.Empty, info.Slice(0, infoOffset), wrapKey);
                byte[] wrapAad = new byte[EphemeralKeyLength + deviceBytes.Length];
                ephemeralPublic.CopyTo(wrapAad, 0);
                deviceBytes.CopyTo(wrapAad.AsSpan(EphemeralKeyLength));
                if (!AesGcm256.TryOpen(wrapKey, wrapNonce, wrappedKey, wrapAad, contentKey))
                {
                    throw new EnvelopeException(EnvelopeError.WrapAuthFailed);
                }

                if (!AesGcm256.TryOpen(contentKey, contentNonce, ciphertext, header, wrapper))
                {
                    throw new EnvelopeException(EnvelopeError.ContentAuthFailed);
                }

                return ReadWrapper(wrapper, envelope, offset, ciphertextLength, header, ciphertext, signature);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ikm);
                CryptographicOperations.ZeroMemory(wrapKey);
                CryptographicOperations.ZeroMemory(contentKey);
                CryptographicOperations.ZeroMemory(wrapper);
            }
        }

        /// <summary>
        /// Encrypts content for a set of recipient devices with fresh randomness.
        /// </summary>
        /// <param name="content">The message content, at most <see cref="MaxContentBytes"/> bytes.</param>
        /// <param name="sender">The sender.</param>
        /// <param name="devices">The recipient devices.</param>
        /// <param name="conversationId">The conversation identifier, or null.</param>
        /// <returns>The envelope and the wrapped and skipped device identifiers.</returns>
        /// <exception cref="ArgumentNullException">The sender or device list is null.</exception>
        /// <exception cref="ArgumentException">The sender identifiers or device identifiers are invalid or duplicated, or more than 64 devices are valid.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The content is larger than <see cref="MaxContentBytes"/>.</exception>
        /// <exception cref="EnvelopeException">Every device was skipped (<see cref="EnvelopeError.NoValidRecipients"/>).</exception>
        public static EncryptedEnvelope EncryptForDevices(ReadOnlySpan<byte> content, SenderIdentity sender, IReadOnlyList<RecipientDevice> devices, string? conversationId)
        {
            ArgumentNullException.ThrowIfNull(sender);
            ArgumentNullException.ThrowIfNull(devices);
            int needed = devices.Count;
            if (needed > MaxRecipients)
            {
                throw new ArgumentException("A message can hold at most " + MaxRecipients.ToString(System.Globalization.CultureInfo.InvariantCulture) + " recipients.", nameof(devices));
            }

            byte[] ephemeralPrivateKey = SecretBuffer.Allocate(EphemeralKeyLength);
            byte[] contentKey = SecretBuffer.Allocate(ContentKeyLength);
            byte[] contentNonce = new byte[NonceLength];
            List<byte[]> wrapNonces = new List<byte[]>(needed);
            try
            {
                RandomNumberGenerator.Fill(ephemeralPrivateKey);
                RandomNumberGenerator.Fill(contentKey);
                RandomNumberGenerator.Fill(contentNonce);
                for (int index = 0; index < needed; index++)
                {
                    byte[] wrapNonce = new byte[NonceLength];
                    RandomNumberGenerator.Fill(wrapNonce);
                    wrapNonces.Add(wrapNonce);
                }

                EncryptRandomness randomness = new EncryptRandomness(ephemeralPrivateKey, contentKey, contentNonce, wrapNonces);
                return EncryptForDevices(content, sender, devices, conversationId, randomness);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ephemeralPrivateKey);
                CryptographicOperations.ZeroMemory(contentKey);
            }
        }

        /// <summary>
        /// Encrypts content with caller supplied randomness. Internal so tests and the vector generator can reproduce
        /// the bytes.
        /// </summary>
        /// <param name="content">The message content.</param>
        /// <param name="sender">The sender.</param>
        /// <param name="devices">The recipient devices.</param>
        /// <param name="conversationId">The conversation identifier, or null.</param>
        /// <param name="randomness">The ephemeral key, content key, content nonce and wrap nonces.</param>
        /// <returns>The envelope and the wrapped and skipped device identifiers.</returns>
        internal static EncryptedEnvelope EncryptForDevices(ReadOnlySpan<byte> content, SenderIdentity sender, IReadOnlyList<RecipientDevice> devices, string? conversationId, EncryptRandomness randomness)
        {
            ValidateInputs(content, sender, devices, randomness);

            byte[] ephemeralPublic = new byte[EphemeralKeyLength];
            X25519.PublicKeyFromPrivate(randomness.EphemeralPrivateKey, ephemeralPublic);
            Span<byte> userBytes = stackalloc byte[256];
            int userLength = EncodeUser(sender, userBytes);

            Span<byte> senderDeviceBytes = stackalloc byte[IdentityText.MaximumDeviceIdLength];
            int senderDeviceLength = EncodeDevice(sender, senderDeviceBytes);

            Span<byte> conversationBytes = stackalloc byte[256];
            int conversationLength = EncodeConversation(conversationId, conversationBytes);

            List<PreparedRecipient> prepared = new List<PreparedRecipient>(devices.Count);
            List<string> skipped = new List<string>();
            PrepareRecipients(devices, randomness, ephemeralPublic, skipped, prepared);

            if (prepared.Count == 0)
            {
                throw new EnvelopeException(EnvelopeError.NoValidRecipients);
            }

            prepared.Sort(static (left, right) => string.CompareOrdinal(left.Device.DeviceId, right.Device.DeviceId));
            if (randomness.WrapNonces.Count < prepared.Count)
            {
                throw new ArgumentException("The randomness has too few wrap nonces.", nameof(randomness));
            }

            List<string> wrapped = new List<string>(prepared.Count);
            List<byte[]> wrappedKeys = new List<byte[]>(prepared.Count);

            try
            {
                WrapKeys(prepared, ephemeralPublic, randomness, wrapped, wrappedKeys);

                int headerLength = GetHeaderLength(prepared);

                int wrapperLength = IdentityKeyLength + 1 + userLength + 1 + senderDeviceLength + 1 + conversationLength + 4 + content.Length;
                byte[] wrapper = SecretBuffer.Allocate(wrapperLength);
                byte[] contentCiphertext = new byte[wrapperLength + TagLength];
                byte[] signature = new byte[SignatureLength];
                try
                {
                    Span<byte> wrapperSpan = wrapper.AsSpan(0, wrapperLength);
                    byte[] identityPublic = sender.Identity.PublicKey.ToArray();
                    identityPublic.CopyTo(wrapperSpan);
                    int wrapperOffset = IdentityKeyLength;
                    wrapperSpan[wrapperOffset] = (byte)userLength;
                    wrapperOffset++;
                    userBytes.Slice(0, userLength).CopyTo(wrapperSpan.Slice(wrapperOffset));
                    wrapperOffset += userLength;
                    wrapperSpan[wrapperOffset] = (byte)senderDeviceLength;
                    wrapperOffset++;
                    senderDeviceBytes.Slice(0, senderDeviceLength).CopyTo(wrapperSpan.Slice(wrapperOffset));
                    wrapperOffset += senderDeviceLength;
                    wrapperSpan[wrapperOffset] = (byte)conversationLength;
                    wrapperOffset++;
                    conversationBytes.Slice(0, conversationLength).CopyTo(wrapperSpan.Slice(wrapperOffset));
                    wrapperOffset += conversationLength;
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(wrapperSpan.Slice(wrapperOffset), (uint)content.Length);
                    wrapperOffset += 4;
                    content.CopyTo(wrapperSpan.Slice(wrapperOffset));

                    int totalLength = headerLength + 4 + contentCiphertext.Length + SignatureLength;
                    byte[] envelope = GC.AllocateUninitializedArray<byte>(totalLength, pinned: true);
                    bool built = false;
                    try
                    {
                        int offset = WriteHeader(envelope, ephemeralPublic, randomness, prepared, wrappedKeys);

                        ReadOnlySpan<byte> header = envelope.AsSpan(0, headerLength);
                        AesGcm256.Seal(randomness.ContentKey, randomness.ContentNonce, wrapperSpan, header, contentCiphertext);
                        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(envelope.AsSpan(offset), (uint)contentCiphertext.Length);
                        offset += 4;
                        contentCiphertext.CopyTo(envelope, offset);
                        offset += contentCiphertext.Length;
                        int signatureMessageLength = SignatureLabel.Length + 1 + envelope.Length - SignatureLength;
                        byte[] signatureMessage = SecretBuffer.Allocate(signatureMessageLength);
                        try
                        {
                            Span<byte> signatureMessageSpan = signatureMessage.AsSpan(0, signatureMessageLength);
                            SignatureLabel.CopyTo(signatureMessageSpan);
                            signatureMessageSpan[SignatureLabel.Length] = 0;
                            envelope.AsSpan(0, offset).CopyTo(signatureMessageSpan.Slice(SignatureLabel.Length + 1));
                            sender.Identity.Sign(signatureMessageSpan, signature);
                            signature.CopyTo(envelope, offset);
                            EncryptedEnvelope result = new EncryptedEnvelope(envelope, wrapped, skipped);
                            built = true;
                            return result;
                        }
                        finally
                        {
                            CryptographicOperations.ZeroMemory(signatureMessage);
                        }
                    }
                    finally
                    {
                        if (!built)
                        {
                            CryptographicOperations.ZeroMemory(envelope);
                        }
                    }
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(wrapper);
                    CryptographicOperations.ZeroMemory(contentCiphertext);
                    CryptographicOperations.ZeroMemory(signature);
                }
            }
            finally
            {
                foreach (PreparedRecipient recipient in prepared)
                {
                    CryptographicOperations.ZeroMemory(recipient.Ikm);
                }
            }
        }

        private static void AgreeKeys(ReadOnlySpan<byte> signedPrekeyPrivate, byte[] ephemeralPublic, byte[] ikm, uint oneTimeId, bool hasOneTime, Func<uint, byte[]?> oneTimePrekeyLookup)
        {
            if (!X25519.TryAgree(signedPrekeyPrivate, ephemeralPublic, ikm.AsSpan(0, 32)))
            {
                throw new EnvelopeException(EnvelopeError.LowOrderPoint);
            }

            uint entryOneTimeId = oneTimeId;
            if (hasOneTime)
            {
                byte[]? oneTimePrivate = oneTimePrekeyLookup(entryOneTimeId);
                if (oneTimePrivate == null)
                {
                    throw new EnvelopeException(EnvelopeError.UnknownOneTimePrekey);
                }

                bool agreed = oneTimePrivate.Length == EphemeralKeyLength && X25519.TryAgree(oneTimePrivate, ephemeralPublic, ikm.AsSpan(32, 32));
                if (!agreed)
                {
                    throw new EnvelopeException(EnvelopeError.LowOrderPoint);
                }
            }
        }

        private static int EncodeConversation(string? conversationId, Span<byte> conversationBytes)
        {
            int conversationLength = 0;
            if (conversationId != null && !IdentityText.TryEncode(conversationId, 0, 255, conversationBytes, out conversationLength))
            {
                throw new ArgumentException("A conversation identifier must be at most 255 UTF-8 bytes.", nameof(conversationId));
            }
            return conversationLength;
        }

        private static int EncodeDevice(SenderIdentity sender, Span<byte> senderDeviceBytes)
        {
            int senderDeviceLength = 0;
            if (sender.DeviceId != null && !IdentityText.TryEncodeDeviceId(sender.DeviceId, senderDeviceBytes, out senderDeviceLength))
            {
                throw new ArgumentException("A sender device identifier must be 1 to 128 printable ASCII bytes.", nameof(sender));
            }
            return senderDeviceLength;
        }

        private static int EncodeUser(SenderIdentity sender, Span<byte> userBytes)
        {
            if (!IdentityText.TryEncode(sender.UserId, 1, 255, userBytes, out int userLength))
            {
                throw new ArgumentException("A sender user identifier must be 1 to 255 UTF-8 bytes.", nameof(sender));
            }
            return userLength;
        }

        private static int GetHeaderLength(List<PreparedRecipient> prepared)
        {
            int headerLength = 1 + EphemeralKeyLength + NonceLength + 2;
            for (int index = 0; index < prepared.Count; index++)
            {
                PreparedRecipient recipient = prepared[index];
                headerLength += 1 + recipient.DeviceIdBytes.Length + 1 + (recipient.UseOneTime ? 4 : 0) + NonceLength + WrappedKeyLength;
            }
            return headerLength;
        }

        private static bool MatchesDeviceId(ReadOnlySpan<byte> idBytes, string deviceId)
        {
            if (deviceId == null || deviceId.Length != idBytes.Length)
            {
                return false;
            }

            for (int index = 0; index < idBytes.Length; index++)
            {
                if (deviceId[index] != idBytes[index])
                {
                    return false;
                }
            }

            return true;
        }

        private static void PrepareDevice(RecipientDevice device, bool useOneTime, EncryptRandomness randomness, byte[] ephemeralPublic, List<string> skipped, List<PreparedRecipient> prepared)
        {
            byte[] ikm = SecretBuffer.Allocate(useOneTime ? 64 : 32);
            bool agreed;
            try
            {
                agreed = X25519.TryAgree(randomness.EphemeralPrivateKey, device.SignedPrekeyPublic, ikm.AsSpan(0, 32));
                if (agreed && useOneTime)
                {
                    agreed = X25519.TryAgree(randomness.EphemeralPrivateKey, device.OneTimePrekeyPublic!, ikm.AsSpan(32, 32));
                }

                if (!agreed)
                {
                    skipped.Add(device.DeviceId);
                    return;
                }

                prepared.Add(new PreparedRecipient(device, useOneTime, ikm, ephemeralPublic));
                ikm = Array.Empty<byte>();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(ikm);
            }
        }

        private static void PrepareRecipients(IReadOnlyList<RecipientDevice> devices, EncryptRandomness randomness, byte[] ephemeralPublic, List<string> skipped, List<PreparedRecipient> prepared)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < devices.Count; index++)
            {
                RecipientDevice device = devices[index];
                if (device == null || !IdentityText.IsValidDeviceId(device.DeviceId))
                {
                    if (device != null)
                    {
                        skipped.Add(device.DeviceId);
                    }

                    continue;
                }

                if (!seen.Add(device.DeviceId))
                {
                    throw new ArgumentException("Every recipient device identifier must be unique.", nameof(devices));
                }

                if (!ValidateDevice(device, skipped, out bool useOneTime))
                {
                    continue;
                }

                PrepareDevice(device, useOneTime, randomness, ephemeralPublic, skipped, prepared);
            }
        }

        private static int ReadCiphertextLength(ReadOnlySpan<byte> envelope, scoped ref int offset)
        {
            if (offset + 4 > envelope.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            int ciphertextLength = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(envelope.Slice(offset, 4));
            offset += 4;
            if (ciphertextLength < TagLength || ciphertextLength > MaxCiphertextLength || ciphertextLength > envelope.Length - offset - SignatureLength)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            if (envelope.Length != offset + ciphertextLength + SignatureLength)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }
            return ciphertextLength;
        }

        private static (byte[] PublicKey, byte[] Nonce, int Count) ReadHeader(ReadOnlySpan<byte> envelope, scoped ref int offset)
        {
            byte format = envelope[offset];
            offset++;
            if (format != Format)
            {
                throw new EnvelopeException(EnvelopeError.UnsupportedFormat);
            }

            byte[] ephemeralPublic = envelope.Slice(offset, EphemeralKeyLength).ToArray();
            offset += EphemeralKeyLength;
            byte[] contentNonce = envelope.Slice(offset, NonceLength).ToArray();
            offset += NonceLength;
            int recipientCount = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(envelope.Slice(offset, 2));
            offset += 2;
            if (recipientCount > MaxRecipients)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            if (recipientCount == 0)
            {
                throw new EnvelopeException(EnvelopeError.NoRecipientEntry);
            }
            return (ephemeralPublic, contentNonce, recipientCount);
        }

        private static (bool Present, uint Id) ReadPrekeyFlag(ReadOnlySpan<byte> envelope, scoped ref int offset)
        {
            byte flags = envelope[offset];
            offset++;
            if ((flags & ~OneTimePrekeyFlag) != 0)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            bool entryOneTime = (flags & OneTimePrekeyFlag) != 0;
            uint entryOneTimeId = 0;
            if (entryOneTime)
            {
                if (offset + 4 > envelope.Length)
                {
                    throw new EnvelopeException(EnvelopeError.Malformed);
                }

                entryOneTimeId = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(envelope.Slice(offset, 4));
                offset += 4;
            }
            return (entryOneTime, entryOneTimeId);
        }

        private static (bool HasOneTime, uint OneTimeId, byte[] Nonce, byte[] WrappedKey, string? DeviceId) ReadRecipient(ReadOnlySpan<byte> envelope, scoped ref int offset, int recipientCount, string myDeviceId)
        {
            bool found = false;
            bool hasOneTime = false;
            uint oneTimeId = 0;
            byte[] wrapNonce = Array.Empty<byte>();
            byte[] wrappedKey = Array.Empty<byte>();
            string? deviceId = null;
            for (int index = 0; index < recipientCount; index++)
            {
                ReadOnlySpan<byte> idBytes = ReadRecipientId(envelope, ref offset);
                (bool entryOneTime, uint entryOneTimeId) = ReadPrekeyFlag(envelope, ref offset);

                if (offset + NonceLength + WrappedKeyLength > envelope.Length)
                {
                    throw new EnvelopeException(EnvelopeError.Malformed);
                }

                if (!found && MatchesDeviceId(idBytes, myDeviceId))
                {
                    found = true;
                    hasOneTime = entryOneTime;
                    oneTimeId = entryOneTimeId;
                    wrapNonce = envelope.Slice(offset, NonceLength).ToArray();
                    wrappedKey = envelope.Slice(offset + NonceLength, WrappedKeyLength).ToArray();
                    deviceId = Encoding.ASCII.GetString(idBytes);
                }

                offset += NonceLength + WrappedKeyLength;
            }

            if (!found)
            {
                throw new EnvelopeException(EnvelopeError.NoRecipientEntry);
            }
            return (hasOneTime, oneTimeId, wrapNonce, wrappedKey, deviceId);
        }

        private static ReadOnlySpan<byte> ReadRecipientId(ReadOnlySpan<byte> envelope, scoped ref int offset)
        {
            if (offset + 1 > envelope.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            int idLength = envelope[offset];
            offset++;
            if (idLength < 1 || idLength > IdentityText.MaximumDeviceIdLength || offset + idLength + 1 + NonceLength + WrappedKeyLength > envelope.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            ReadOnlySpan<byte> idBytes = envelope.Slice(offset, idLength);
            offset += idLength;
            return idBytes;
        }

        private static (byte[] Key, string UserId, string? DeviceId) ReadSender(byte[] wrapper, ref int wrapperOffset)
        {
            if (wrapper.Length < IdentityKeyLength + 1)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            byte[] senderIdentityKey = wrapper.AsSpan(0, IdentityKeyLength).ToArray();
            wrapperOffset += IdentityKeyLength;
            int userLength = wrapper[wrapperOffset];
            wrapperOffset++;
            if (userLength < 1 || wrapperOffset + userLength + 1 > wrapper.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            string senderUserId = Encoding.UTF8.GetString(wrapper, wrapperOffset, userLength);
            wrapperOffset += userLength;
            int senderDeviceLength = wrapper[wrapperOffset];
            wrapperOffset++;
            if (wrapperOffset + senderDeviceLength + 1 > wrapper.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            string? senderDeviceId = null;
            if (senderDeviceLength > 0)
            {
                senderDeviceId = Encoding.ASCII.GetString(wrapper, wrapperOffset, senderDeviceLength);
            }

            wrapperOffset += senderDeviceLength;
            return (senderIdentityKey, senderUserId, senderDeviceId);
        }

        private static DecryptedEnvelope ReadWrapper(byte[] wrapper, ReadOnlySpan<byte> envelope, int offset, int ciphertextLength, ReadOnlySpan<byte> header, ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> signature)
        {
            int wrapperOffset = 0;
            (byte[] senderIdentityKey, string senderUserId, string? senderDeviceId) = ReadSender(wrapper, ref wrapperOffset);
            int conversationLength = wrapper[wrapperOffset];
            wrapperOffset++;
            if (wrapperOffset + conversationLength + 4 > wrapper.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            string? conversationId = null;
            if (conversationLength > 0)
            {
                conversationId = Encoding.UTF8.GetString(wrapper, wrapperOffset, conversationLength);
            }

            wrapperOffset += conversationLength;
            int contentLength = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(wrapper.AsSpan(wrapperOffset, 4));
            wrapperOffset += 4;
            if (contentLength < 0 || contentLength > MaxContentBytes || wrapperOffset + contentLength != wrapper.Length)
            {
                throw new EnvelopeException(EnvelopeError.Malformed);
            }

            byte[] content = SecretBuffer.Allocate(contentLength);
            bool handedOff = false;
            try
            {
                wrapper.AsSpan(wrapperOffset, contentLength).CopyTo(content);
                int signatureMessageLength = SignatureLabel.Length + 1 + header.Length + 4 + ciphertext.Length;
                byte[] signatureMessage = SecretBuffer.Allocate(signatureMessageLength);
                try
                {
                    Span<byte> signatureMessageSpan = signatureMessage.AsSpan(0, signatureMessageLength);
                    SignatureLabel.CopyTo(signatureMessageSpan);
                    signatureMessageSpan[SignatureLabel.Length] = 0;
                    envelope.Slice(0, offset + ciphertextLength).CopyTo(signatureMessageSpan.Slice(SignatureLabel.Length + 1));
                    if (!Ed25519.VerifyStrict(senderIdentityKey, signatureMessageSpan, signature))
                    {
                        throw new EnvelopeException(EnvelopeError.SignatureInvalid);
                    }
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(signatureMessage);
                }

                handedOff = true;
                return new DecryptedEnvelope(senderIdentityKey, senderUserId, senderDeviceId, conversationId, content);
            }
            finally
            {
                if (!handedOff)
                {
                    CryptographicOperations.ZeroMemory(content);
                }
            }
        }

        private static bool ValidateDevice(RecipientDevice device, List<string> skipped, out bool useOneTime)
        {
            useOneTime = false;
            if (device.IdentityPublicKey.Length != IdentityKeyLength || device.SignedPrekeyPublic.Length != EphemeralKeyLength || device.SignedPrekeySignature.Length != SignatureLength)
            {
                skipped.Add(device.DeviceId);
                return false;
            }

            if (!KeyBundles.VerifySignedPrekey(device.IdentityPublicKey, device.SignedPrekeyId, device.SignedPrekeyPublic, device.SignedPrekeySignature))
            {
                skipped.Add(device.DeviceId);
                return false;
            }

            useOneTime = device.OneTimePrekeyId.HasValue && device.OneTimePrekeyPublic != null;
            if (device.OneTimePrekeyId.HasValue != (device.OneTimePrekeyPublic != null) || (device.OneTimePrekeyPublic != null && device.OneTimePrekeyPublic.Length != EphemeralKeyLength))
            {
                skipped.Add(device.DeviceId);
                return false;
            }
            return true;
        }

        private static void ValidateInputs(ReadOnlySpan<byte> content, SenderIdentity sender, IReadOnlyList<RecipientDevice> devices, EncryptRandomness randomness)
        {
            ArgumentNullException.ThrowIfNull(sender);
            ArgumentNullException.ThrowIfNull(devices);
            ArgumentNullException.ThrowIfNull(randomness);
            if (content.Length > MaxContentBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(content), "A message can hold at most " + MaxContentBytes.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes.");
            }

            if (randomness.EphemeralPrivateKey.Length != EphemeralKeyLength || randomness.ContentKey.Length != ContentKeyLength || randomness.ContentNonce.Length != NonceLength)
            {
                throw new ArgumentException("The randomness has the wrong lengths.", nameof(randomness));
            }

            if (devices.Count > MaxRecipients)
            {
                throw new ArgumentException("A message can hold at most " + MaxRecipients.ToString(System.Globalization.CultureInfo.InvariantCulture) + " recipients.", nameof(devices));
            }
        }

        private static void WrapKeys(List<PreparedRecipient> prepared, byte[] ephemeralPublic, EncryptRandomness randomness, List<string> wrapped, List<byte[]> wrappedKeys)
        {
            Span<byte> info = stackalloc byte[WrapKeyLabel.Length + 1 + EphemeralKeyLength + 1 + IdentityText.MaximumDeviceIdLength + 1 + 4];
            for (int index = 0; index < prepared.Count; index++)
            {
                PreparedRecipient recipient = prepared[index];
                byte[] deviceIdBytes = recipient.DeviceIdBytes;
                WrapKeyLabel.CopyTo(info);
                int offset = WrapKeyLabel.Length;
                info[offset] = 0;
                offset++;
                ephemeralPublic.CopyTo(info.Slice(offset));
                offset += EphemeralKeyLength;
                info[offset] = (byte)deviceIdBytes.Length;
                offset++;
                deviceIdBytes.CopyTo(info.Slice(offset));
                offset += deviceIdBytes.Length;
                byte flags = recipient.UseOneTime ? OneTimePrekeyFlag : (byte)0;
                info[offset] = flags;
                offset++;
                if (recipient.UseOneTime)
                {
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(info.Slice(offset), recipient.Device.OneTimePrekeyId!.Value);
                    offset += 4;
                }

                byte[] wrapKey = SecretBuffer.Allocate(ContentKeyLength);
                byte[] wrappedKey = new byte[WrappedKeyLength];
                try
                {
                    Hkdf.DeriveSha256(recipient.Ikm, ReadOnlySpan<byte>.Empty, info.Slice(0, offset), wrapKey);
                    byte[] aad = new byte[EphemeralKeyLength + deviceIdBytes.Length];
                    ephemeralPublic.CopyTo(aad, 0);
                    deviceIdBytes.CopyTo(aad, EphemeralKeyLength);
                    byte[] wrapNonce = randomness.WrapNonces[index];
                    AesGcm256.Seal(wrapKey, wrapNonce, randomness.ContentKey, aad, wrappedKey);
                    wrapped.Add(recipient.Device.DeviceId);
                    wrappedKeys.Add(wrappedKey);
                    recipient.WrapNonce = wrapNonce;
                    wrappedKey = Array.Empty<byte>();
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(wrapKey);
                    if (wrappedKey.Length > 0)
                    {
                        CryptographicOperations.ZeroMemory(wrappedKey);
                    }
                }
            }
        }

        private static int WriteHeader(byte[] envelope, byte[] ephemeralPublic, EncryptRandomness randomness, List<PreparedRecipient> prepared, List<byte[]> wrappedKeys)
        {
            int offset = 0;
            envelope[offset] = Format;
            offset++;
            ephemeralPublic.CopyTo(envelope, offset);
            offset += EphemeralKeyLength;
            randomness.ContentNonce.CopyTo(envelope, offset);
            offset += NonceLength;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(envelope.AsSpan(offset), (ushort)prepared.Count);
            offset += 2;
            for (int index = 0; index < prepared.Count; index++)
            {
                PreparedRecipient recipient = prepared[index];
                envelope[offset] = (byte)recipient.DeviceIdBytes.Length;
                offset++;
                recipient.DeviceIdBytes.CopyTo(envelope, offset);
                offset += recipient.DeviceIdBytes.Length;
                envelope[offset] = recipient.UseOneTime ? OneTimePrekeyFlag : (byte)0;
                offset++;
                if (recipient.UseOneTime)
                {
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(envelope.AsSpan(offset), recipient.Device.OneTimePrekeyId!.Value);
                    offset += 4;
                }

                recipient.WrapNonce!.CopyTo(envelope, offset);
                offset += NonceLength;
                wrappedKeys[index].CopyTo(envelope, offset);
                offset += WrappedKeyLength;
            }
            return offset;
        }

        private sealed class PreparedRecipient
        {
            internal PreparedRecipient(RecipientDevice device, bool useOneTime, byte[] ikm, byte[] ephemeralPublic)
            {
                Device = device;
                UseOneTime = useOneTime;
                Ikm = ikm;
                DeviceIdBytes = Encoding.ASCII.GetBytes(device.DeviceId);
                EphemeralPublicLength = ephemeralPublic.Length;
            }

            internal RecipientDevice Device { get; }

            internal byte[] DeviceIdBytes { get; }

            internal int EphemeralPublicLength { get; }

            internal byte[] Ikm { get; }

            internal bool UseOneTime { get; }

            internal byte[]? WrapNonce { get; set; }
        }
    }
}
