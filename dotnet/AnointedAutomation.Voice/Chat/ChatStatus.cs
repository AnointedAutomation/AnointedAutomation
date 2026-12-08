// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>Result of one chat relay request. Sent as the first byte of the matching result frame.</summary>
    public enum ChatStatus : byte
    {
        /// <summary>No answer was read.</summary>
        Unknown = 0,
        /// <summary>The request was accepted.</summary>
        Ok = 1,
        /// <summary>The frame could not be decoded, or its length is wrong.</summary>
        Malformed = 2,
        /// <summary>A signature on the request did not verify.</summary>
        BadSignature = 3,
        /// <summary>The device already published another identity key, which stays pinned.</summary>
        IdentityMismatch = 4,
        /// <summary>The account or device is not known.</summary>
        UnknownRecipient = 5,
        /// <summary>The request names more recipients than the relay allows.</summary>
        TooManyRecipients = 6,
        /// <summary>The payload is larger than the relay allows.</summary>
        TooLarge = 7,
        /// <summary>The recipient's offline queue is full.</summary>
        QueueFull = 8,
        /// <summary>The connection sent faster than the relay allows.</summary>
        RateLimited = 9,
        /// <summary>The abuse report did not verify, or the reporter is over its hourly limit.</summary>
        InvalidReport = 10
    }
}
