// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Optimization.Logging;
using Google.GenAI;
using Google.GenAI.Types;

namespace AnointedAutomation.Concepts.Gemini
{
    /// <summary>
    /// The Gemini implementation of the core <see cref="ILanguageModel"/> port, through the official Google Gen AI .NET SDK.
    /// One <see cref="Complete(string, CancellationToken)"/> call is one GenerateContent request: the core prompt already asks for everything at once,
    /// and the reply is constrained to the core reply schema with structured outputs. 429, 408, 5xx, network
    /// errors and timeouts are retried with exponential backoff up to <see cref="GeminiLanguageModelOptions.MaxAttempts"/>
    /// and then raised as <see cref="GeminiTransientException"/>; 401 and 403 raise
    /// <see cref="GeminiConfigurationException"/> at once. Answers are not cached here: HybridReasoner caches by
    /// prompt and model. The API key is never logged.
    /// </summary>
    public sealed class GeminiLanguageModel : IStructuredLanguageModel
    {
        internal const string SystemInstruction =
            "You answer for the AnointedAutomation.Concepts reasoning engine. Reply with exactly one JSON object that matches "
            + "the JSON schema in the user's message, answering every field in this single reply. No prose, no code fences.";

        private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);
        private readonly int maxAttempts;
        private readonly int maxTokens;
        private readonly int retryBaseDelayMilliseconds;

        private readonly Client client;
        private readonly string model;
        private readonly string replySchema;
        private readonly ConcurrentDictionary<string, string> schemas =
            new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Creates the adapter. Throws <see cref="GeminiConfigurationException"/> when a required option is missing.
        /// </summary>
        /// <param name="handler">The HTTP handler pipeline the SDK sends through (from IHttpMessageHandlerFactory in DI). Not disposed here.</param>
        /// <param name="options">The required settings.</param>
        public GeminiLanguageModel(HttpMessageHandler handler, GeminiLanguageModelOptions options)
        {
            ArgumentNullException.ThrowIfNull(handler);
            ArgumentNullException.ThrowIfNull(options);

            if (!options.IsValid)
            {
                IReadOnlyList<string> problems = options.Problems();
                GeminiConfigurationException invalid = new GeminiConfigurationException(
                    "Gemini language model configuration is invalid: " + string.Join("; ", problems) + ".", null);
                LogMessage.Critical($"Gemini language model is misconfigured: {string.Join("; ", problems)}", invalid);
                throw invalid;
            }

            model = options.Model;
            maxTokens = options.MaxTokens;
            maxAttempts = options.MaxAttempts;
            retryBaseDelayMilliseconds = options.RetryBaseDelayMilliseconds;
            replySchema = ReplySchemaFormat.Create();

            // The SDK enforces TimeoutSeconds per call, so the HttpClient's own 100 second limit must not cut in first.
            HttpClient httpClient = new HttpClient(new RetryAfterRecorder(handler), false) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
            client = new Client(
                apiKey: options.ApiKey,
                httpOptions: new HttpOptions
                {
                    Timeout = options.TimeoutSeconds * 1000,
                    RetryOptions = new HttpRetryOptions { Attempts = 1 },
                },
                clientOptions: new ClientOptions { HttpClientFactory = () => httpClient });
        }

        /// <inheritdoc />
        public string Name => "gemini/" + model;

        /// <inheritdoc />
        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            return CompleteWith(prompt, replySchema, ct);
        }

        /// <inheritdoc />
        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(replySchema))
            {
                throw new ArgumentException("The reply schema is empty.", nameof(replySchema));
            }

            return CompleteWith(prompt, schemas.GetOrAdd(replySchema, ReplySchemaFormat.Create), ct);
        }

        private async Task<string> CompleteWith(string prompt, string schemaText, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                throw new ArgumentException("The prompt is empty.", nameof(prompt));
            }

            // A caller's cancellation is shutdown, not a failure: honor it before the SDK can start a call.
            ct.ThrowIfCancellationRequested();

            int attempt = 0;
            while (true)
            {
                attempt++;
                RetryAfterSlot retryAfter = new RetryAfterSlot();
                RetryAfterRecorder.Current.Value = retryAfter;
                string? reply = await TryComplete(prompt, schemaText, attempt, retryAfter, ct).ConfigureAwait(false);
                if (reply != null)
                {
                    return reply;
                }
            }
        }

        private async Task LogAndBackoff(Exception ex, string kind, int attempt, TimeSpan? retryAfter, CancellationToken ct)
        {
            // A caller's cancellation is shutdown, not a failure: rethrow it quietly instead of retrying.
            ct.ThrowIfCancellationRequested();
            if (attempt >= maxAttempts)
            {
                GeminiTransientException failed = new GeminiTransientException(
                    "The Gemini API kept failing (" + kind + ") for model " + model + " after " + attempt + " attempts.", attempt, ex);
                LogMessage.Error($"Gemini request to model {model} failed after {attempt} attempts; last error: {kind}.", failed);
                throw failed;
            }

            // The server's Retry-After hint wins when present; otherwise exponential backoff. Both are capped.
            double wanted = retryAfter.HasValue ? retryAfter.Value.TotalMilliseconds : retryBaseDelayMilliseconds * Math.Pow(2, attempt - 1);
            double milliseconds = Math.Min(wanted, MaxBackoff.TotalMilliseconds);
            TimeSpan delay = TimeSpan.FromMilliseconds(milliseconds);
            LogMessage.Warning($"Gemini transient failure ({kind}) on attempt {attempt} of {maxAttempts} for model {model}; retrying in {(long)milliseconds} ms.", ex);
            await Task.Delay(delay, ct).ConfigureAwait(false);
        }

        private GeminiConfigurationException LogAuthFailure(Exception ex, int status)
        {
            GeminiConfigurationException failed = new GeminiConfigurationException(
                "The Gemini API rejected the configured API key or its permissions (HTTP " + status + ") for model " + model + ".", ex);
            LogMessage.Critical($"Gemini rejected the configured credentials with HTTP {status} for model {model}; fix the ApiKey setting.", failed);
            return failed;
        }

        private string ReadText(GenerateContentResponse response)
        {
            string? text = response.Text;
            if (string.IsNullOrEmpty(text))
            {
                LogMessage.Warning($"Gemini model {model} returned no text; the parser will reject the reply.");
                return string.Empty;
            }

            return text;
        }

        private async Task<string?> TryComplete(string prompt, string schemaText, int attempt, RetryAfterSlot retryAfter, CancellationToken ct)
        {
            try
            {
                // A JsonNode can have only one parent, so the schema is parsed into a fresh node for every call.
                GenerateContentConfig config = new GenerateContentConfig
                {
                    SystemInstruction = new Content { Parts = new List<Part> { new Part { Text = SystemInstruction } } },
                    MaxOutputTokens = maxTokens,
                    ResponseMimeType = "application/json",
                    ResponseJsonSchema = JsonNode.Parse(schemaText),
                };
                GenerateContentResponse response = await client.Models.GenerateContentAsync(model, prompt, config, ct).ConfigureAwait(false);
                return ReadText(response);
            }
            catch (ClientError ex) when (ex.StatusCode == 401 || ex.StatusCode == 403)
            {
                throw LogAuthFailure(ex, ex.StatusCode);
            }
            catch (ClientError ex) when (ex.StatusCode == 429)
            {
                await LogAndBackoff(ex, "429 rate limit", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ClientError ex) when (ex.StatusCode == 408)
            {
                await LogAndBackoff(ex, "408 request timeout", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ServerError ex)
            {
                await LogAndBackoff(ex, "5xx server error", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ApiException ex)
            {
                LogMessage.Error($"Gemini request to model {model} failed with a non-retryable error (HTTP {ex.StatusCode}, status {ex.Status}) on attempt {attempt}.", ex);
                throw;
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                await LogAndBackoff(ex, "timeout", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                await LogAndBackoff(ex, "timeout", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                await LogAndBackoff(ex, "network error", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }

            return null;
        }
    }
}
