// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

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
}
