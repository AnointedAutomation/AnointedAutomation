// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// The result of one chat relay request. <see cref="Unknown"/> is the zero value.
    /// </summary>
    public enum ChatStatus : byte
    {
        /// <summary>No result was read.</summary>
        Unknown = 0,
        /// <summary>The request succeeded.</summary>
        Ok = 1,
        /// <summary>The payload could not be decoded.</summary>
        Malformed = 2,
        /// <summary>A signed prekey signature did not verify.</summary>
        BadSignature = 3,
        /// <summary>The device id is already fixed to a different identity key.</summary>
        IdentityMismatch = 4,
        /// <summary>A recipient device is not known to the store.</summary>
        UnknownRecipient = 5,
        /// <summary>Too many recipients or devices were requested.</summary>
        TooManyRecipients = 6,
        /// <summary>A payload, envelope or report message is too large.</summary>
        TooLarge = 7,
        /// <summary>The recipient queue is full.</summary>
        QueueFull = 8,
        /// <summary>The connection or user is above its rate limit.</summary>
        RateLimited = 9,
        /// <summary>A report did not verify against its commitment and stamp.</summary>
        InvalidReport = 10
    }
}
