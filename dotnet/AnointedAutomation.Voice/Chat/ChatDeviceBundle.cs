// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// One device bundle returned by a fetch, including the one one-time prekey the relay claimed for this fetch.
    /// </summary>
    public sealed class ChatDeviceBundle
    {
        private readonly byte[] _identityKey;
        private readonly byte[]? _oneTimePrekeyPublic;
        private readonly byte[] _signedPrekey;
        private readonly byte[] _signedPrekeySignature;

        /// <summary>Creates a device bundle.</summary>
        /// <param name="deviceId">The device identifier.</param>
        /// <param name="identityKey">The 32 byte identity public key.</param>
        /// <param name="registrationId">The device registration id.</param>
        /// <param name="signedPrekeyId">The signed prekey id.</param>
        /// <param name="signedPrekey">The 32 byte signed prekey public key.</param>
        /// <param name="signedPrekeySignature">The 64 byte identity signature over the signed prekey.</param>
        /// <param name="oneTimePrekeyId">The claimed one-time prekey id, or null.</param>
        /// <param name="oneTimePrekeyPublic">The claimed 32 byte one-time prekey public key, or null.</param>
        public ChatDeviceBundle(string deviceId, byte[] identityKey, uint registrationId, uint signedPrekeyId, byte[] signedPrekey, byte[] signedPrekeySignature, uint? oneTimePrekeyId, byte[]? oneTimePrekeyPublic)
        {
            ArgumentNullException.ThrowIfNull(deviceId);
            ArgumentNullException.ThrowIfNull(identityKey);
            ArgumentNullException.ThrowIfNull(signedPrekey);
            ArgumentNullException.ThrowIfNull(signedPrekeySignature);
            DeviceId = deviceId;
            _identityKey = (byte[])identityKey.Clone();
            RegistrationId = registrationId;
            SignedPrekeyId = signedPrekeyId;
            _signedPrekey = (byte[])signedPrekey.Clone();
            _signedPrekeySignature = (byte[])signedPrekeySignature.Clone();
            OneTimePrekeyId = oneTimePrekeyId;
            _oneTimePrekeyPublic = oneTimePrekeyPublic == null ? null : (byte[])oneTimePrekeyPublic.Clone();
        }

        /// <summary>The device identifier.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string DeviceId { get; }

        /// <summary>The 32 byte Ed25519 identity public key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ReadOnlyMemory<byte> IdentityKey
        {
            get { return _identityKey; }
        }

        /// <summary>The claimed one-time prekey id, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public uint? OneTimePrekeyId { get; }

        /// <summary>The claimed 32 byte one-time prekey public key, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public ReadOnlyMemory<byte>? OneTimePrekeyPublic
        {
            get
            {
                if (_oneTimePrekeyPublic == null)
                {
                    return null;
                }

                return _oneTimePrekeyPublic;
            }
        }

        /// <summary>The device registration id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public uint RegistrationId { get; }

        /// <summary>The 32 byte signed prekey public key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> SignedPrekey
        {
            get { return _signedPrekey; }
        }

        /// <summary>The signed prekey id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public uint SignedPrekeyId { get; }

        /// <summary>The 64 byte identity signature over the signed prekey.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public ReadOnlyMemory<byte> SignedPrekeySignature
        {
            get { return _signedPrekeySignature; }
        }
    }
}
