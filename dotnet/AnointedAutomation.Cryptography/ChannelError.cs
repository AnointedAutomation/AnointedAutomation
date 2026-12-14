// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Why a channel message could not be decrypted. <see cref="None"/> is the zero value.
    /// </summary>
    public enum ChannelError
    {
        /// <summary>No error.</summary>
        None = 0,
        /// <summary>The wire is not a well formed channel message.</summary>
        Malformed = 1,
        /// <summary>The format byte is not a format this library writes.</summary>
        UnsupportedFormat = 2,
        /// <summary>The keyring holds no key for the message epoch.</summary>
        UnknownEpoch = 3,
        /// <summary>The sender signature did not verify.</summary>
        SignatureInvalid = 4,
        /// <summary>The ciphertext did not authenticate.</summary>
        ContentAuthFailed = 5,
        /// <summary>The replay ledger already claimed this message id.</summary>
        Replay = 6
    }
}
