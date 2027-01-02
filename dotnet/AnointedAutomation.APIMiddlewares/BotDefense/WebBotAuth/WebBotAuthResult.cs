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
    /// The result of one verification: a status, a human readable reason, and the agent and key when they were
    /// identified.
    /// </summary>
    public sealed class WebBotAuthResult
    {
        private WebBotAuthResult(WebBotAuthStatus status, string reason, string? keyId, string? agent)
        {
            this.status = status;
            Reason = reason;
            KeyId = keyId;
            Agent = agent;
        }

        /// <summary>The agent origin named by Signature-Agent, when it was readable.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Agent { get; }

        /// <summary>The key id that verified, when one did.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? KeyId { get; }

        /// <summary>Why the verification ended that way.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Reason { get; }

        /// <summary>How the verification ended.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public WebBotAuthStatus status { get; }

        /// <summary>True only when <see cref="status"/> is <see cref="WebBotAuthStatus.Verified"/>.</summary>
        public bool verified
        {
            get { return status == WebBotAuthStatus.Verified; }
        }

        /// <summary>A key directory that could not be fetched or parsed.</summary>
        /// <param name="reason">Why it was unavailable.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult DirectoryUnavailable(string reason, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.DirectoryUnavailable, reason, null, agent);
        }

        /// <summary>A signature that did not verify.</summary>
        /// <param name="reason">Why it failed.</param>
        /// <param name="keyId">The key id that was tried, when known.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Invalid(string reason, string? keyId = null, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.InvalidSignature, reason, keyId, agent);
        }

        /// <summary>Signature headers that could not be parsed.</summary>
        /// <param name="reason">What was wrong.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Malformed(string reason, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Malformed, reason, null, agent);
        }

        /// <summary>Renders <c>status: reason</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return status + ": " + Reason;
        }

        /// <summary>A request with no signature headers.</summary>
        /// <param name="reason">Why it counts as unsigned.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Unsigned(string reason)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Unsigned, reason, null, null);
        }

        /// <summary>An algorithm this build cannot verify.</summary>
        /// <param name="reason">Which algorithm and how to support it.</param>
        /// <param name="keyId">The key id, when known.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Unsupported(string reason, string? keyId = null, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.UnsupportedAlgorithm, reason, keyId, agent);
        }

        /// <summary>A verified request.</summary>
        /// <param name="keyId">The key id that verified.</param>
        /// <param name="agent">The agent origin.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Verified(string keyId, string agent)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Verified, "Signature verified with key '" + keyId + "'.", keyId, agent);
        }
    }
}
