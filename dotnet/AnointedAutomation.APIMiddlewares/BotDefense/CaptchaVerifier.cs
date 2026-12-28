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
    /// <summary>Supported captcha providers.</summary>
    public enum CaptchaProvider
    {
        /// <summary>Google reCAPTCHA v3 (score based).</summary>
        ReCaptchaV3 = 1,

        /// <summary>Cloudflare Turnstile.</summary>
        Turnstile = 2,

        /// <summary>hCaptcha.</summary>
        HCaptcha = 3
    }

    /// <summary>The verdict on one captcha token.</summary>
    public sealed class CaptchaResult
    {
        /// <summary>Gets or sets a short reason when the token did not pass.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the provider's score, when it gave one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public double? Score { get; set; }

        /// <summary>Gets or sets whether the token passed (valid and, when a score exists, at or above the threshold).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Success { get; set; }
    }

    /// <summary>Verifies captcha tokens server side.</summary>
    public interface ICaptchaVerifier
    {
        /// <summary>
        /// Verifies a token. Never throws for provider or network failures: those return a failed result (fail closed).
        /// </summary>
        /// <param name="token">The token the browser sent.</param>
        /// <param name="remoteIp">The client IP, or null.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The verdict.</returns>
        Task<CaptchaResult> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken);
    }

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

    /// <summary>
    /// reCAPTCHA v3, Turnstile and hCaptcha all share the same "siteverify" protocol (POST secret, response and
    /// remoteip; JSON back with success, an optional score and error-codes), so one verifier covers them. A
    /// provider outage, bad response or missing score where one is required logs at Error and fails closed.
    /// </summary>
    public sealed class CaptchaVerifier : ICaptchaVerifier
    {
        private readonly CaptchaProvider _provider;
        private readonly HttpClient _client;
        private readonly CaptchaOptions _options;
        private readonly string _secretKey;

        /// <summary>
        /// Initializes a new instance of the <see cref="CaptchaVerifier"/> class.
        /// </summary>
        /// <param name="client">The HTTP client.</param>
        /// <param name="options">The options (validated here).</param>
        public CaptchaVerifier(HttpClient client, CaptchaOptions options)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(options);
            options.Validate();
            _client = client;
            _options = options;
            _provider = options.RequireProvider();
            _secretKey = options.RequireSecretKey();
        }

        /// <inheritdoc />
        public async Task<CaptchaResult> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return new CaptchaResult { Success = false, Reason = "missing captcha token" };
            }
            try
            {
                List<KeyValuePair<string, string>> form = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("secret", _secretKey),
                    new KeyValuePair<string, string>("response", token)
                };
                if (!string.IsNullOrEmpty(remoteIp))
                {
                    form.Add(new KeyValuePair<string, string>("remoteip", remoteIp));
                }
                using (FormUrlEncodedContent content = new FormUrlEncodedContent(form))
                using (HttpResponseMessage response = await _client.PostAsync(_options.ResolveVerifyUrl(), content, cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    return Interpret(body);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
             {
                 throw;
             }
             catch (HttpRequestException ex) when (ExceptionPolicy.CanRecover(ex))
             {
                 IPBlacklistMiddleware.AddLog(LogMessage.Error("Captcha verification with " + _provider + " failed; rejecting the token (fail closed).", ex));
                 throw;
             }
             catch (TaskCanceledException ex) when (ExceptionPolicy.CanRecover(ex))
             {
                 IPBlacklistMiddleware.AddLog(LogMessage.Error("Captcha verification with " + _provider + " failed; rejecting the token (fail closed).", ex));
                 throw;
             }
catch (Exception ex)
              {
                  IPBlacklistMiddleware.AddLog(LogMessage.Error("Captcha verification with " + _provider + " failed; rejecting the token (fail closed).", ex));
                  if (!ExceptionPolicy.CanRecover(ex))
                  {
                      throw;
                  }
                  else
                  {
                      return new CaptchaResult { Success = false, Reason = "Captcha verification failed" };
                  }
              }
        }

        private static string ErrorCodes(JsonElement root)
        {
            JsonElement codes;
            if (root.TryGetProperty("error-codes", out codes) && codes.ValueKind == JsonValueKind.Array)
            {
                List<string> list = new List<string>();
                foreach (JsonElement code in codes.EnumerateArray())
                {
                    list.Add(code.ToString());
                }
                return string.Join(",", list);
            }
            return "no error codes";
        }

        private CaptchaResult Interpret(string body)
        {
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                JsonElement root = document.RootElement;
                JsonElement successElement;
                if (!root.TryGetProperty("success", out successElement) || successElement.ValueKind == JsonValueKind.Null)
                {
                    throw new FormatException("Captcha response had no 'success' field.");
                }
                bool success = successElement.GetBoolean();
                double? score = null;
                JsonElement scoreElement;
                if (root.TryGetProperty("score", out scoreElement) && scoreElement.ValueKind == JsonValueKind.Number)
                {
                    score = scoreElement.GetDouble();
                }
                if (!success)
                {
                    return new CaptchaResult { Success = false, Score = score, Reason = "provider rejected the token: " + ErrorCodes(root) };
                }
                if (_provider == CaptchaProvider.ReCaptchaV3 && !score.HasValue)
                {
                    throw new FormatException("reCAPTCHA v3 response had no score.");
                }
                if (score.HasValue && score.Value < _options.MinScore)
                {
                    return new CaptchaResult
                    {
                        Success = false,
                        Score = score,
                        Reason = "score " + score.Value.ToString("0.00", CultureInfo.InvariantCulture) + " is below " + _options.MinScore.ToString("0.00", CultureInfo.InvariantCulture)
                    };
                }
                return new CaptchaResult { Success = true, Score = score };
            }
        }
    }
}
