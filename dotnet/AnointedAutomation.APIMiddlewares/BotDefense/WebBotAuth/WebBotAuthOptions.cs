// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>
    /// Limits for Web Bot Auth verification. The defaults follow the IETF Web Bot Auth draft: a key directory is
    /// cached for an hour, and a signature made more than five minutes ago is stale (allow for clock skew).
    /// </summary>
    public sealed class WebBotAuthOptions
    {
        /// <summary>
        /// When true, a key directory may be fetched from loopback or a private network. Off by default, so a
        /// Signature-Agent header chosen by an attacker cannot make the server probe its own network. Turn it on
        /// only for an agent you host yourself.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool AllowPrivateHosts { get; set; }

        /// <summary>How far a created/expires time may be off before it counts as invalid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>How long a fetched key directory is reused.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TimeSpan KeyDirectoryCacheFor { get; set; } = TimeSpan.FromHours(1);

        /// <summary>The well-known path appended to a Signature-Agent origin.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string KeyDirectoryPath { get; set; } = "/.well-known/http-message-signatures-directory";

        /// <summary>The most key directories cached; beyond it the oldest entry is dropped.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MaxCachedDirectories { get; set; } = 500;

        /// <summary>The most bytes read from one key directory.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int MaxKeyDirectoryBytes { get; set; } = 256 * 1024;

        /// <summary>How old a signature may be. <see cref="TimeSpan.Zero"/> disables the age check; expires still applies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan MaxSignatureAge { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>The most nonces the replay guard remembers per signer (agent origin plus key id).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public int ReplayCapacity { get; set; } = 10000;

        /// <summary>Whether a nonce is remembered and replayed nonces are rejected. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool ReplayGuardEnabled { get; set; }

        /// <summary>Whether Signature-Agent must be an https origin. On by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool RequireHttps { get; set; } = true;

        /// <summary>Resolves a key directory host for the guard. Defaults to the system resolver; tests replace it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>Throws when the options cannot work, so a bad configuration fails at startup.</summary>
        /// <exception cref="InvalidOperationException">A value is out of range.</exception>
        public void Validate()
        {
            if (KeyDirectoryCacheFor <= TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth KeyDirectoryCacheFor must be positive.");
            }
            if (ClockSkew < TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth ClockSkew must not be negative.");
            }
            if (MaxSignatureAge < TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth MaxSignatureAge must not be negative.");
            }
            if (MaxCachedDirectories < 1 || ReplayCapacity < 1 || MaxKeyDirectoryBytes < 1)
            {
                throw new InvalidOperationException("WebBotAuth limits must be positive.");
            }
            if (KeyDirectoryPath.Length == 0 || !KeyDirectoryPath.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("WebBotAuth KeyDirectoryPath must start with \"/\".");
            }
        }
    }
}
