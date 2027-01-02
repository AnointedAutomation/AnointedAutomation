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
}
