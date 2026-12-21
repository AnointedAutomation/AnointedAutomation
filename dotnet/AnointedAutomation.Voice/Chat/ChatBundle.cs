// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// The public keys a device publishes: its Ed25519 identity, one signed X25519 prekey and zero or more one-time
    /// X25519 prekeys. It holds no private key.
    /// </summary>
    public sealed class ChatBundle
    {
        private readonly byte[] _identityKey;
        private readonly IReadOnlyList<uint> _oneTimePrekeyIds;
        private readonly IReadOnlyList<byte[]> _oneTimePrekeyPublicKeys;
        private readonly byte[] _signedPrekey;
        private readonly byte[] _signedPrekeySignature;

        /// <summary>Creates a bundle from the values a device publishes.</summary>
        /// <param name="identityKey">The 32 byte identity public key.</param>
        /// <param name="registrationId">The device registration id.</param>
        /// <param name="signedPrekeyId">The signed prekey id.</param>
        /// <param name="signedPrekey">The 32 byte signed prekey public key.</param>
        /// <param name="signedPrekeySignature">The 64 byte identity signature over the signed prekey.</param>
        /// <param name="oneTimePrekeyIds">The one-time prekey ids.</param>
        /// <param name="oneTimePrekeyPublicKeys">The matching 32 byte one-time prekey public keys.</param>
        public ChatBundle(byte[] identityKey, uint registrationId, uint signedPrekeyId, byte[] signedPrekey, byte[] signedPrekeySignature, IReadOnlyList<uint> oneTimePrekeyIds, IReadOnlyList<byte[]> oneTimePrekeyPublicKeys)
        {
            ArgumentNullException.ThrowIfNull(identityKey);
            ArgumentNullException.ThrowIfNull(signedPrekey);
            ArgumentNullException.ThrowIfNull(signedPrekeySignature);
            ArgumentNullException.ThrowIfNull(oneTimePrekeyIds);
            ArgumentNullException.ThrowIfNull(oneTimePrekeyPublicKeys);
            if (oneTimePrekeyIds.Count != oneTimePrekeyPublicKeys.Count)
            {
                throw new ArgumentException("Every one-time prekey id needs one public key.", nameof(oneTimePrekeyPublicKeys));
            }

            _identityKey = (byte[])identityKey.Clone();
            _signedPrekey = (byte[])signedPrekey.Clone();
            _signedPrekeySignature = (byte[])signedPrekeySignature.Clone();
            List<byte[]> keys = new List<byte[]>(oneTimePrekeyPublicKeys.Count);
            for (int index = 0; index < oneTimePrekeyPublicKeys.Count; index++)
            {
                keys.Add((byte[])oneTimePrekeyPublicKeys[index].Clone());
            }

            List<uint> ids = new List<uint>(oneTimePrekeyIds);
            _oneTimePrekeyIds = ids;
            _oneTimePrekeyPublicKeys = keys;
            RegistrationId = registrationId;
            SignedPrekeyId = signedPrekeyId;
        }

        /// <summary>The 32 byte Ed25519 identity public key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ReadOnlyMemory<byte> IdentityKey
        {
            get { return _identityKey; }
        }

        /// <summary>The one-time prekey ids.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<uint> OneTimePrekeyIds
        {
            get { return _oneTimePrekeyIds; }
        }

        /// <summary>The matching 32 byte one-time prekey public keys.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<byte[]> OneTimePrekeyPublicKeys
        {
            get { return _oneTimePrekeyPublicKeys; }
        }

        /// <summary>The device registration id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public uint RegistrationId { get; }

        /// <summary>The 32 byte signed prekey public key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ReadOnlyMemory<byte> SignedPrekey
        {
            get { return _signedPrekey; }
        }

        /// <summary>The signed prekey id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public uint SignedPrekeyId { get; }

        /// <summary>The 64 byte identity signature over the signed prekey.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> SignedPrekeySignature
        {
            get { return _signedPrekeySignature; }
        }
    }
}
