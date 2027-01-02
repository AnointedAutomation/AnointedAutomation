// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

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
}
