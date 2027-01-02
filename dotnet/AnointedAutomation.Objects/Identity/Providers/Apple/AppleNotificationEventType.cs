// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{

    /// <summary>
    /// Sign in with Apple notification event types. 0 is reserved for a type this library does not know.
    /// </summary>
    public enum AppleNotificationEventType
    {
        /// <summary>An event type this library does not recognize (any unrecognized wire string reads as this).</summary>
        [EnumMember(Value = "unknown")]
        Unknown = 0,

        /// <summary>The user stopped forwarding mail from the private relay address.</summary>
        [EnumMember(Value = "email-disabled")]
        EmailDisabled = 1,

        /// <summary>The user resumed forwarding mail from the private relay address.</summary>
        [EnumMember(Value = "email-enabled")]
        EmailEnabled = 2,

        /// <summary>The user stopped using Sign in with Apple with this app.</summary>
        [EnumMember(Value = "consent-revoked")]
        ConsentRevoked = 3,

        /// <summary>The user deleted their Apple account.</summary>
        [EnumMember(Value = "account-delete")]
        AccountDelete = 4
    }
}
