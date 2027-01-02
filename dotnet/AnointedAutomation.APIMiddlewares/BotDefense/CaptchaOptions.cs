// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>Options for <see cref="CaptchaVerifier"/>.</summary>
    public class CaptchaOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "Captcha";

        /// <summary>Gets or sets the least score that passes when the provider returns one (reCAPTCHA v3, hCaptcha Enterprise).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public double MinScore { get; set; } = 0.5;

        /// <summary>Gets or sets the provider. Required.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public CaptchaProvider? Provider { get; set; }

        /// <summary>Gets or sets the provider's secret key. Required; load it from your secret store, never commit it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? SecretKey { get; set; }

        /// <summary>Gets or sets an alternate verify URL (self-hosted proxy or tests); null uses the provider's official one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? VerifyUrl { get; set; }

        /// <summary>
        /// Gets the verify URL in effect.
        /// </summary>
        /// <returns>The override or the provider's official URL.</returns>
        public string ResolveVerifyUrl()
        {
            if (!string.IsNullOrWhiteSpace(VerifyUrl))
            {
                return VerifyUrl;
            }
            CaptchaProvider provider = RequireProvider();
            if (provider == CaptchaProvider.ReCaptchaV3)
            {
                return "https://www.google.com/recaptcha/api/siteverify";
            }
            if (provider == CaptchaProvider.Turnstile)
            {
                return "https://challenges.cloudflare.com/turnstile/v0/siteverify";
            }
            return "https://api.hcaptcha.com/siteverify";
        }

        /// <summary>
        /// Throws when the options cannot work.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown for missing values.</exception>
        public void Validate()
        {
            _ = RequireProvider();
            _ = RequireSecretKey();
            if (MinScore < 0 || MinScore > 1)
            {
                throw new InvalidOperationException("Captcha MinScore must be between 0 and 1.");
            }
        }

        /// <summary>
        /// Returns the provider, throwing when it has not been set.
        /// </summary>
        /// <returns>The provider.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the provider is not set.</exception>
        internal CaptchaProvider RequireProvider()
        {
            if (!Provider.HasValue)
            {
                throw new InvalidOperationException("Captcha Provider is not set.");
            }
            return Provider.Value;
        }

        /// <summary>
        /// Returns the secret key, throwing when it has not been set.
        /// </summary>
        /// <returns>The secret key.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the key is missing or blank.</exception>
        internal string RequireSecretKey()
        {
            string? key = SecretKey;
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException("Captcha SecretKey is not set.");
            }
            return key;
        }
    }
}
