// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Voice
{

    /// <summary>Why a voice token was rejected.</summary>
    public enum VoiceTokenError
    {
        /// <summary>The token is valid.</summary>
        None = 0,
        /// <summary>Wrong shape, bad encoding, wrong field count or unparsable numbers.</summary>
        Malformed = 1,
        /// <summary>The HMAC signature does not match.</summary>
        BadSignature = 2,
        /// <summary>The expiry time has passed.</summary>
        Expired = 3,
        /// <summary>The token lives longer than the maximum lifetime (5 minutes).</summary>
        LifetimeTooLong = 4,
        /// <summary>The issue time is in the future beyond the allowed clock skew.</summary>
        NotYetValid = 5,
        /// <summary>The user or room id is not a valid voice id.</summary>
        InvalidId = 6
    }
}
