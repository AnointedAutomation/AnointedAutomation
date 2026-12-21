// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The output of <see cref="MessageFranking.Seal"/>: the content the sender encrypts, which begins with the secret
    /// franking key, and the commitment the sender sends to the relay beside the envelope.
    /// </summary>
    public sealed class FrankedContent
    {
        /// <summary>Creates franked content from the sealed bytes and the sender commitment.</summary>
        /// <param name="content">The franking key followed by the message.</param>
        /// <param name="commitment">The 32 byte commitment.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The content is shorter than a franking key or the commitment is not 32 bytes.</exception>
        public FrankedContent(byte[] content, byte[] commitment)
        {
            ArgumentNullException.ThrowIfNull(content);
            ArgumentNullException.ThrowIfNull(commitment);
            if (content.Length < MessageFranking.Length)
            {
                throw new ArgumentException("Franked content must hold a 32 byte franking key.", nameof(content));
            }

            if (commitment.Length != MessageFranking.Length)
            {
                throw new ArgumentException("A franking commitment must be 32 bytes.", nameof(commitment));
            }

            Content = (byte[])content.Clone();
            Commitment = (byte[])commitment.Clone();
        }

        [System.Text.Json.Serialization.JsonInclude]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        private byte[] Commitment { get; }

        [System.Text.Json.Serialization.JsonInclude]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        private byte[] Content { get; }

        /// <summary>Copies the commitment sent to the relay.</summary>
        public byte[] CopyCommitment() => (byte[])Commitment.Clone();

        /// <summary>Copies the content for encryption, including the franking key.</summary>
        public byte[] CopyContent() => (byte[])Content.Clone();
    }
}
