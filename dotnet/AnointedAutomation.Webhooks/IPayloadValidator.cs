// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// The caller's check that a payload really came from the provider it claims: an HMAC over the bytes with the
    /// shared secret, a digest the provider published, or whatever that provider's scheme needs. The package owns no
    /// signature scheme, so it never guesses one for you.
    /// </summary>
    public interface IPayloadValidator
    {
        /// <summary>
        /// Tells whether the payload is authentic. The bytes are the ones the provider sent; a validator that
        /// re-serializes before checking checks its own serialization instead.
        /// </summary>
        /// <param name="payload">The original payload bytes.</param>
        /// <param name="headers">The headers that arrived with the payload, so a signature header can be read.</param>
        /// <returns>True when the payload authenticates; false when it does not or the signature is missing.</returns>
        bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers);
    }
}
