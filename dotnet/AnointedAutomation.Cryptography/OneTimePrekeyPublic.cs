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
}
