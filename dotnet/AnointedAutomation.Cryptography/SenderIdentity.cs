// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The sender of a message: their identity keys, user identifier and optional device identifier.
    /// </summary>
    public sealed class SenderIdentity
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SenderIdentity"/> class.
        /// </summary>
        /// <param name="identity">The sender's identity keys.</param>
        /// <param name="userId">The sender's user identifier, 1 to 255 UTF-8 bytes.</param>
        /// <param name="deviceId">The sender's device identifier, or null.</param>
        public SenderIdentity(IdentityKeys identity, string userId, string? deviceId)
        {
            Identity = identity;
            UserId = userId;
            DeviceId = deviceId;
        }

        /// <summary>
        /// Gets the sender's device identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? DeviceId { get; }

        /// <summary>
        /// Gets the sender's identity keys.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IdentityKeys Identity { get; }

        /// <summary>
        /// Gets the sender's user identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string UserId { get; }
    }
}
