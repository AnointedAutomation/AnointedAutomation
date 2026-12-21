// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography
{
    /// <summary>Identifies the sender and receipt time recorded by the relay.</summary>
    public readonly struct FrankingMetadata
    {
        /// <summary>The sending device identifier.</summary>
        public required string SenderDeviceId { get; init; }

        /// <summary>The authenticated sender identifier.</summary>
        public required string SenderUserId { get; init; }

        /// <summary>The relay receive time in Unix milliseconds.</summary>
        public required long ServerTimeMs { get; init; }
    }
}
