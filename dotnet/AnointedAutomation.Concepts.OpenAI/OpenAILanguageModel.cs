// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Optimization.Logging;
using OpenAI;
using OpenAI.Chat;

namespace AnointedAutomation.Concepts.OpenAI
{
    /// <summary>
    /// The OpenAI implementation of the core <see cref="ILanguageModel"/> port, through the official OpenAI .NET SDK.
    /// One <see cref="Complete(string, CancellationToken)"/> call is one Chat Completions request: the core prompt already asks for everything at once,
    /// and the reply is constrained to the core reply schema with structured outputs. 429, 408, 5xx, network
    /// errors and timeouts are retried with exponential backoff up to <see cref="OpenAILanguageModelOptions.MaxAttempts"/>
    /// and then raised as <see cref="OpenAITransientException"/>; 401 and 403 raise
    /// <see cref="OpenAIConfigurationException"/> at once. Answers are not cached here: HybridReasoner caches by
    /// prompt and model. The API key is never logged.
    /// </summary>
    public sealed class OpenAILanguageModel : IStructuredLanguageModel
    {
        internal const string SystemInstruction =
            "You answer for the AnointedAutomation.Concepts reasoning engine. Reply with exactly one JSON object that matches "
            + "the JSON schema in the user's message, answering every field in this single reply. No prose, no code fences.";

        private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);
        private readonly int maxAttempts;
        private readonly int maxTokens;
        private readonly int retryBaseDelayMilliseconds;

        private readonly ChatClient client;
        private readonly string model;
        private readonly string replySchema;
        private readonly ConcurrentDictionary<string, string> schemas =
            new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Creates the adapter. Throws <see cref="OpenAIConfigurationException"/> when a required option is missing.
        /// </summary>
        /// <param name="handler">The HTTP handler pipeline the SDK sends through (from IHttpMessageHandlerFactory in DI). Not disposed here.</param>
        /// <param name="options">The required settings.</param>
        public OpenAILanguageModel(HttpMessageHandler handler, OpenAILanguageModelOptions options)
        {
            ArgumentNullException.ThrowIfNull(handler);
            ArgumentNullException.ThrowIfNull(options);

            if (!options.IsValid)
            {
                IReadOnlyList<string> problems = options.Problems();
                OpenAIConfigurationException invalid = new OpenAIConfigurationException(
                    "OpenAI language model configuration is invalid: " + string.Join("; ", problems) + ".", null);
                LogMessage.Critical($"OpenAI language model is misconfigured: {string.Join("; ", problems)}", invalid);
                throw invalid;
            }

            model = options.Model;
            maxTokens = options.MaxTokens;
            maxAttempts = options.MaxAttempts;
            retryBaseDelayMilliseconds = options.RetryBaseDelayMilliseconds;
            replySchema = ReplySchemaFormat.Create();
            client = new ChatClient(options.Model, new ApiKeyCredential(options.ApiKey), new OpenAIClientOptions
            {
                // The SDK's own retries would multiply our attempts, so they are off.
                RetryPolicy = new ClientRetryPolicy(0),
                NetworkTimeout = TimeSpan.FromSeconds(options.TimeoutSeconds),
                // The SDK enforces TimeoutSeconds per call, so the HttpClient's own 100 second limit must not cut in first.
                Transport = new HttpClientPipelineTransport(new HttpClient(new RetryAfterRecorder(handler), false) { Timeout = System.Threading.Timeout.InfiniteTimeSpan }),
            });
        }

        /// <inheritdoc />
        public string Name => "openai/" + model;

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

            ChatCompletionOptions completionOptions = new ChatCompletionOptions
            {
                MaxOutputTokenCount = maxTokens,
                ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat("reply", BinaryData.FromString(schemaText), jsonSchemaIsStrict: true),
            };

            int attempt = 0;
            while (true)
            {
                attempt++;
                RetryAfterSlot retryAfter = new RetryAfterSlot();
                RetryAfterRecorder.Current.Value = retryAfter;
                string? reply = await TryComplete(prompt, completionOptions, attempt, retryAfter, ct).ConfigureAwait(false);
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
                OpenAITransientException failed = new OpenAITransientException(
                    "The OpenAI API kept failing (" + kind + ") for model " + model + " after " + attempt + " attempts.", attempt, ex);
                LogMessage.Error($"OpenAI request to model {model} failed after {attempt} attempts; last error: {kind}.", failed);
                throw failed;
            }

            // The server's Retry-After hint wins when present; otherwise exponential backoff. Both are capped.
            double wanted = retryAfter.HasValue ? retryAfter.Value.TotalMilliseconds : retryBaseDelayMilliseconds * Math.Pow(2, attempt - 1);
            double milliseconds = Math.Min(wanted, MaxBackoff.TotalMilliseconds);
            TimeSpan delay = TimeSpan.FromMilliseconds(milliseconds);
            LogMessage.Warning($"OpenAI transient failure ({kind}) on attempt {attempt} of {maxAttempts} for model {model}; retrying in {(long)milliseconds} ms.", ex);
            await Task.Delay(delay, ct).ConfigureAwait(false);
        }

        private OpenAIConfigurationException LogAuthFailure(Exception ex, int status)
        {
            OpenAIConfigurationException failed = new OpenAIConfigurationException(
                "The OpenAI API rejected the configured API key or its permissions (HTTP " + status + ") for model " + model + ".", ex);
            LogMessage.Critical($"OpenAI rejected the configured credentials with HTTP {status} for model {model}; fix the ApiKey setting.", failed);
            return failed;
        }

        private string ReadText(ChatCompletion completion)
        {
            StringBuilder text = new StringBuilder();
            foreach (ChatMessageContentPart part in completion.Content)
            {
                if (part.Kind == ChatMessageContentPartKind.Text)
                {
                    text.Append(part.Text);
                }
            }

            if (!string.IsNullOrEmpty(completion.Refusal))
            {
                LogMessage.Warning($"OpenAI model {model} refused the request (completion {completion.Id}, finish reason {completion.FinishReason}).");
            }

            if (text.Length == 0)
            {
                LogMessage.Warning($"OpenAI model {model} returned no text (completion {completion.Id}, finish reason {completion.FinishReason}); the parser will reject the reply.");
            }

            return text.ToString();
        }

        private async Task<string?> TryComplete(string prompt, ChatCompletionOptions completionOptions, int attempt, RetryAfterSlot retryAfter, CancellationToken ct)
        {
            try
            {
                ClientResult<ChatCompletion> result = await client.CompleteChatAsync(
                    new ChatMessage[] { new SystemChatMessage(SystemInstruction), new UserChatMessage(prompt) },
                    completionOptions,
                    ct).ConfigureAwait(false);
                return ReadText(result.Value);
            }
            catch (ClientResultException ex) when (ex.Status == 401 || ex.Status == 403)
            {
                throw LogAuthFailure(ex, ex.Status);
            }
            catch (ClientResultException ex) when (ex.Status == 429)
            {
                await LogAndBackoff(ex, "429 rate limit", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ClientResultException ex) when (ex.Status == 408)
            {
                await LogAndBackoff(ex, "408 request timeout", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ClientResultException ex) when (ex.Status >= 500 && ex.Status <= 599)
            {
                await LogAndBackoff(ex, "5xx server error", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ClientResultException ex) when (ex.Status == 0)
            {
                await LogAndBackoff(ex, "network error", attempt, retryAfter.Delay, ct).ConfigureAwait(false);
            }
            catch (ClientResultException ex)
            {
                LogMessage.Error($"OpenAI request to model {model} failed with a non-retryable error (HTTP {ex.Status}) on attempt {attempt}.", ex);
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
