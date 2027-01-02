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

    /// <summary>
    /// Form-level bot checks: a hidden honeypot field and a signed render-time token that proves how long the form
    /// was open. The guard only decides and logs (Warning, with IP, rule and path); the caller answers a bot with a
    /// normal-looking success response so the bot learns nothing.
    /// </summary>
    public sealed class FormBotGuard
    {
        private readonly Func<DateTimeOffset> _clock;
        private readonly FormBotGuardOptions _options;
        private readonly IpNetworkList _trustedProxies;

        /// <summary>Initializes a guard that uses the system clock.</summary>
        /// <param name="options">The options (validated here).</param>
        public FormBotGuard(FormBotGuardOptions options) : this(options, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Initializes a guard with a custom clock (tests).</summary>
        /// <param name="options">The options (validated here).</param>
        /// <param name="clock">The clock.</param>
        public FormBotGuard(FormBotGuardOptions options, Func<DateTimeOffset> clock)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(clock);
            options.Validate();
            _options = options;
            _clock = clock;
            _trustedProxies = options.ClientIp.BuildTrustedProxies();
        }

        /// <summary>Gets the honeypot field name to render.</summary>
        public string HoneypotFieldName
        {
            get { return _options.HoneypotFieldName; }
        }

        /// <summary>
        /// Checks a submission.
        /// </summary>
        /// <param name="context">The request (for the log line).</param>
        /// <param name="honeypotValue">The submitted value of the honeypot field.</param>
        /// <param name="timingToken">The submitted timing token.</param>
        /// <returns>Ok, or the first bot signal found.</returns>
        public FormBotCheckResult Check(HttpContext context, string? honeypotValue, string? timingToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!_options.Enabled)
            {
                return FormBotCheckResult.Ok;
            }
            if (!string.IsNullOrEmpty(honeypotValue))
            {
                Log(context, "form honeypot field '" + _options.HoneypotFieldName + "' was filled");
                return FormBotCheckResult.HoneypotFilled;
            }
            if (_options.MinSubmitSeconds > 0)
            {
                long issuedAt;
                if (!TryReadToken(timingToken, out issuedAt))
                {
                    Log(context, "form timing token missing, forged or malformed");
                    return FormBotCheckResult.InvalidTiming;
                }
                TimeSpan age = _clock() - DateTimeOffset.FromUnixTimeSeconds(issuedAt);
                if (age > _options.TokenMaxAge || age < TimeSpan.Zero)
                {
                    Log(context, "form timing token expired or from the future");
                    return FormBotCheckResult.InvalidTiming;
                }
                if (age < TimeSpan.FromSeconds(_options.MinSubmitSeconds))
                {
                    Log(context, "form submitted in " + age.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) + "s, faster than " + _options.MinSubmitSeconds + "s");
                    return FormBotCheckResult.TooFast;
                }
            }
            return FormBotCheckResult.Ok;
        }

        /// <summary>
        /// Creates the signed token to embed in the form when it is rendered.
        /// </summary>
        /// <returns>The token.</returns>
        public string CreateTimingToken()
        {
            string issued = _clock().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            return issued + "." + Sign(issued);
        }

        private void Log(HttpContext context, string rule)
        {
            IPAddress? client = ClientIpResolver.Resolve(context, _trustedProxies, _options.ClientIp.HonorCfConnectingIp, ClientIpResolver.CloudflareEdge, ClientIpHeaderSetting.Effective(_options.ClientIp.ClientIpHeader));
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "FormBotGuard flagged " + (client == null ? "(no client address)" : client.ToString()) + " " + ApiUtility.DescribeRequest(context) + ": " + rule + "."));
        }

        private string Sign(string payload)
        {
            string? key = _options.SigningKey;
            if (string.IsNullOrEmpty(key))
            {
                throw new InvalidOperationException("FormBotGuard needs a SigningKey to create or check a timing token.");
            }
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
            }
        }

        private bool TryReadToken(string? token, out long issuedAt)
        {
            issuedAt = 0;
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }
            int dot = token.IndexOf('.');
            if (dot <= 0 || !long.TryParse(token.Substring(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out issuedAt))
            {
                return false;
            }
            byte[] expected = Encoding.ASCII.GetBytes(Sign(token.Substring(0, dot)));
            byte[] presented = Encoding.ASCII.GetBytes(token.Substring(dot + 1));
            return CryptographicOperations.FixedTimeEquals(expected, presented);
        }
    }
}
