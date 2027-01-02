// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography.Tests
{

    /// <summary>
    /// One RFC 8032 vector: the seed, public key, message and signature, all in hexadecimal.
    /// </summary>
    internal sealed class RfcVector
    {
        /// <summary>
        /// Creates a vector from hexadecimal text.
        /// </summary>
        /// <param name="secret">The seed in hexadecimal.</param>
        /// <param name="publicKey">The public key in hexadecimal.</param>
        /// <param name="message">The message in hexadecimal.</param>
        /// <param name="signature">The signature in hexadecimal.</param>
        internal RfcVector(string secret, string publicKey, string message, string signature)
        {
            Secret = secret;
            PublicKey = publicKey;
            Message = message;
            Signature = signature;
        }

        /// <summary>
        /// Gets the message in hexadecimal.
        /// </summary>
        internal string Message { get; }

        /// <summary>
        /// Gets the public key in hexadecimal.
        /// </summary>
        internal string PublicKey { get; }

        /// <summary>
        /// Gets the seed in hexadecimal.
        /// </summary>
        internal string Secret { get; }

        /// <summary>
        /// Gets the signature in hexadecimal.
        /// </summary>
        internal string Signature { get; }
    }
}
