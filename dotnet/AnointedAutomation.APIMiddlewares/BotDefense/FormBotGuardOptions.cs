// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>Options for <see cref="FormBotGuard"/>. Off by default.</summary>
    public class FormBotGuardOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "FormBotGuard";

        /// <summary>Gets or sets how the client IP is found behind proxies (used for log lines).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public ClientIpOptions ClientIp { get; set; } = new ClientIpOptions();

        /// <summary>Gets or sets whether the guard checks anything. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the name of the hidden field humans never fill (hide it with CSS, not type=hidden, which some bots skip).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string HoneypotFieldName { get; set; } = "website";

        /// <summary>Gets or sets the least seconds between rendering and submitting the form; 0 turns the timing check off.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int MinSubmitSeconds { get; set; }

        /// <summary>Gets or sets the secret used to sign timing tokens. Required when the timing check is on. Read it from your secret store, never commit it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? SigningKey { get; set; }

        /// <summary>Gets or sets how long a timing token stays valid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan TokenMaxAge { get; set; } = TimeSpan.FromHours(2);

        /// <summary>
        /// Throws when the options cannot work.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown for missing or invalid values.</exception>
        public void Validate()
        {
            if (!Enabled)
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(HoneypotFieldName))
            {
                throw new InvalidOperationException("FormBotGuard HoneypotFieldName must be set.");
            }
            if (MinSubmitSeconds < 0)
            {
                throw new InvalidOperationException("FormBotGuard MinSubmitSeconds must not be negative.");
            }
            if (MinSubmitSeconds > 0 && (string.IsNullOrWhiteSpace(SigningKey) || SigningKey.Length < 16))
            {
                throw new InvalidOperationException("FormBotGuard timing check needs a SigningKey of at least 16 characters.");
            }
            if (MinSubmitSeconds > 0 && TokenMaxAge <= TimeSpan.FromSeconds(MinSubmitSeconds))
            {
                throw new InvalidOperationException("FormBotGuard TokenMaxAge must be longer than MinSubmitSeconds.");
            }
            ClientIp.Validate();
        }
    }
}
