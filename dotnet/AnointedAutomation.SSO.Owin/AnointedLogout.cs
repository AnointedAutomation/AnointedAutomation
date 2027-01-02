// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;

namespace AnointedAutomation.SSO.Owin
{
    /// <summary>
    /// A validated back-channel logout: end every session for <see cref="Sub"/> (or <see cref="Sid"/>) and drop
    /// any refresh token you hold for that user.
    /// </summary>
    public class AnointedLogout
    {
        /// <summary>Creates a logout for the token id <paramref name="jti"/>. Set <see cref="Sub"/> and/or <see cref="Sid"/>.</summary>
        /// <param name="jti">The token id. Required.</param>
        /// <exception cref="ArgumentException"><paramref name="jti"/> is null or blank.</exception>
        public AnointedLogout(string jti)
        {
            if (jti == null || string.IsNullOrWhiteSpace(jti))
            {
                throw new ArgumentException("A jti is required.", nameof(jti));
            }
            Jti = jti;
        }

        /// <summary>When the Logout Token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public DateTimeOffset ExpiresAt { get; set; }

        /// <summary>The token id. The same logout retried by the provider carries the same jti.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Jti { get; }

        /// <summary>The grant id, or null when the token named only a sub.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Sid { get; set; }

        /// <summary>The Anointed Automation user id, or null when the token named only a sid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Sub { get; set; }
    }
}
