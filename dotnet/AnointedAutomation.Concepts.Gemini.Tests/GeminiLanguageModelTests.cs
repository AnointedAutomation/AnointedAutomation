// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;
using AnointedAutomation.Optimization.Logging;
using Google.GenAI;
using Xunit;

namespace AnointedAutomation.Concepts.Gemini.Tests
{
    public class GeminiLanguageModelTests
    {

        /// <summary>
        /// Proves 401 and 403 raise GeminiConfigurationException at once, with one Critical log, and never expose the key.
        /// </summary>
        [Theory]
        [InlineData(401, "UNAUTHENTICATED")]
        [InlineData(403, "PERMISSION_DENIED")]
        public async Task AuthErrors_RaiseConfiguration_WithoutRetrying(int status, string statusName)
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Error(status, statusName, "invalid key"));

            GeminiConfigurationException failed = await Assert.ThrowsAsync<GeminiConfigurationException>(() => model.Complete("the prompt", CancellationToken.None));

            Assert.NotNull(failed.InnerException);
            Assert.Single(handler.Requests);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Critical && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
            Assert.DoesNotContain(TestKit.ApiKey, failed.Message, StringComparison.Ordinal);
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves a 400 is logged at Error and the original SDK exception is rethrown without any retry.
        /// </summary>
        [Fact]
        public async Task BadRequest_IsLoggedAndRethrown_WithoutRetrying()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Error(400, "INVALID_ARGUMENT", "bad schema"));

            ClientError failed = await Assert.ThrowsAsync<ClientError>(() => model.Complete("the prompt", CancellationToken.None));

            Assert.Single(handler.Requests);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Error && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a blank caller schema is rejected before any request is sent.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public async Task CallerSchema_Blank_IsRejected_BeforeAnyCall(string? replySchema)
        {
            // A dynamic local carries the possibly null theory value to the non-nullable parameter.
            dynamic? blank = replySchema;
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success("{}"));

            await Assert.ThrowsAsync<ArgumentException>(() => model.Complete("prompt", blank, CancellationToken.None));
            Assert.Empty(handler.Requests);
        }

        /// <summary>
        /// Proves a caller's reply schema replaces the core schema in the request, with its bounds stripped.
        /// </summary>
        [Fact]
        public async Task CallerSchema_IsSentInsteadOfTheCoreSchema()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success("{}"), () => TestKit.Success("{}"));

            await model.Complete("free text", FreeTextPromptComposer.ReplySchema, CancellationToken.None);
            await model.Complete("free text again", FreeTextPromptComposer.ReplySchema, CancellationToken.None);

            Assert.Equal(2, handler.Requests.Count);
            string expectedSchema = ReplySchemaFormat.Create(FreeTextPromptComposer.ReplySchema);
            foreach (string sent in handler.Bodies)
            {
                using (JsonDocument body = JsonDocument.Parse(sent))
                {
                    JsonElement schema = body.RootElement.GetProperty("generationConfig").GetProperty("responseJsonSchema");
                    JsonNode expected = JsonNode.Parse(expectedSchema) ?? throw new InvalidOperationException("The expected schema did not parse.");
                    JsonNode actual = JsonNode.Parse(schema.GetRawText()) ?? throw new InvalidOperationException("The sent schema did not parse.");
                    Assert.True(JsonNode.DeepEquals(expected, WithoutPropertyOrdering(actual)), "the sent schema is the caller's schema, apart from the SDK's propertyOrdering");
                    Assert.Equal(5, schema.GetProperty("required").GetArrayLength());
                    Assert.True(schema.GetProperty("properties").TryGetProperty("originalLanguageWords", out JsonElement _));
                }

                Assert.DoesNotContain("\"minLength\"", sent, StringComparison.Ordinal);
            }

            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves a caller's cancellation is not retried and produces no Warning or Error log.
        /// </summary>
        [Fact]
        public async Task Cancellation_IsNotRetried()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success(TestKit.ValidReply));
            using (CancellationTokenSource cancelled = new CancellationTokenSource())
            {
                await cancelled.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => model.Complete("the prompt", cancelled.Token));
            }

            Assert.True(handler.Requests.Count <= 1);
            Assert.DoesNotContain(logger.Entries, e => e.messageType == MessageType.Warning || e.messageType == MessageType.Error);
        }

        /// <summary>
        /// Proves the SDK's per-call timeout is retried and the second reply succeeds, with one Warning log.
        /// </summary>
        [Fact]
        public async Task ClientTimeout_IsRetried_ThenSucceeds()
        {
            GeminiLanguageModelOptions options = TestKit.Options();
            options.TimeoutSeconds = 1;
            RecordedHandler handler = RecordedHandler.Steps(
                async ct =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
                    throw new InvalidOperationException("The SDK timeout should have cancelled this call.");
                },
                _ => Task.FromResult(TestKit.Success(TestKit.ValidReply)));
            (GeminiLanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, options);

            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Single(logger.Entries, e => e.messageType == MessageType.Warning);
        }

        /// <summary>
        /// Proves an empty prompt is rejected before any request is sent.
        /// </summary>
        [Fact]
        public async Task EmptyPrompt_IsRejected_BeforeAnyCall()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build();

            await Assert.ThrowsAsync<ArgumentException>(() => model.Complete(" ", CancellationToken.None));
            Assert.Empty(handler.Requests);
        }

        /// <summary>
        /// Proves a prose reply that is not the reply schema is rejected by the core parser, not accepted.
        /// </summary>
        [Fact]
        public async Task MalformedReply_IsRejectedByTheCoreParser()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success("Sure! Here is my answer: it is wrong."));

            await Assert.ThrowsAsync<InterpretationRejected>(() => Reasoner(model).Ask(TestKit.AbortionViolatesLove(), CancellationToken.None));
            Assert.Single(handler.Requests);
        }

        /// <summary>
        /// Proves MaxAttempts above the limit is rejected by the options validation.
        /// </summary>
        [Fact]
        public void MaxAttempts_AboveTheLimit_IsRejected()
        {
            GeminiLanguageModelOptions options = TestKit.Options();
            options.MaxAttempts = GeminiLanguageModelOptions.MaxAttemptsLimit + 1;

            Assert.Throws<GeminiConfigurationException>(() => options.ThrowIfInvalid());
        }

        /// <summary>
        /// Proves a missing required setting throws GeminiConfigurationException naming that setting, without the key.
        /// </summary>
        [Theory]
        [InlineData("ApiKey")]
        [InlineData("Model")]
        [InlineData("MaxTokens")]
        [InlineData("TimeoutSeconds")]
        [InlineData("MaxAttempts")]
        [InlineData("RetryBaseDelayMilliseconds")]
        public void MissingConfig_ThrowsConfiguration_AndNamesTheSetting(string setting)
        {
            GeminiLanguageModelOptions options = TestKit.Options();
            switch (setting)
            {
                case "ApiKey": options.ApiKey = null; break;
                case "Model": options.Model = " "; break;
                case "MaxTokens": options.MaxTokens = 0; break;
                case "TimeoutSeconds": options.TimeoutSeconds = 0; break;
                case "MaxAttempts": options.MaxAttempts = 0; break;
                default: options.RetryBaseDelayMilliseconds = 0; break;
            }

            LogStoreCapture logger = LogStoreCapture.Start();
            GeminiConfigurationException failed = Assert.Throws<GeminiConfigurationException>(() => new GeminiLanguageModel(new RecordedHandler(), options));

            Assert.Contains(setting, failed.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(TestKit.ApiKey, failed.Message, StringComparison.Ordinal);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Critical && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a network failure is retried up to MaxAttempts and then raised as GeminiTransientException.
        /// </summary>
        [Fact]
        public async Task NetworkErrors_AreRetried_ThenRaisedAsTransient()
        {
            RecordedHandler handler = RecordedHandler.Steps(
                _ => throw new HttpRequestException("connection reset"),
                _ => throw new HttpRequestException("connection reset"),
                _ => throw new HttpRequestException("connection reset"));
            (GeminiLanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, TestKit.Options());

            GeminiTransientException failed = await Assert.ThrowsAsync<GeminiTransientException>(() => model.Complete("the prompt", CancellationToken.None));

            Assert.Equal(3, failed.Attempts);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(2, logger.Entries.Count(e => e.messageType == MessageType.Warning));
        }

        /// <summary>
        /// Proves a reply with no text part returns the empty string and warns, so the parser rejects it downstream.
        /// </summary>
        [Fact]
        public async Task NoText_IsLoggedAsWarning_AndReturnsEmptyText()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Blocked());

            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(string.Empty, reply);
            Assert.Single(handler.Requests);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.Message != null && e.Message.Contains("returned no text", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a Retry-After hint wins over a much larger local backoff, so the retry waits 0 ms.
        /// </summary>
        [Fact]
        public async Task RateLimited_HonorsRetryAfter_OverTheLocalBackoff()
        {
            GeminiLanguageModelOptions options = TestKit.Options();
            options.RetryBaseDelayMilliseconds = 25000;
            RecordedHandler handler = new RecordedHandler(
                () =>
                {
                    HttpResponseMessage limited = TestKit.Error(429, "RESOURCE_EXHAUSTED", "slow down");
                    limited.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero);
                    return limited;
                },
                () => TestKit.Success(TestKit.ValidReply));
            (GeminiLanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, options);

            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.Message != null && e.Message.Contains("retrying in 0 ms", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a 429 is retried with backoff once and the second reply succeeds.
        /// </summary>
        [Fact]
        public async Task RateLimited_RetriesWithBackoff_ThenSucceeds()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(
                () => TestKit.Error(429, "RESOURCE_EXHAUSTED", "slow down"),
                () => TestKit.Success(TestKit.ValidReply));

            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.ExceptionType != null && e.Message != null && e.Message.Contains("429", StringComparison.Ordinal));
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves the sent core schema keeps the structural keywords and drops only the unsupported bounds.
        /// </summary>
        [Fact]
        public void ReplySchema_DropsOnlyUnsupportedKeywords()
        {
            string schema = ReplySchemaFormat.Create();
            using (JsonDocument parsed = JsonDocument.Parse(schema))
            {
                JsonElement root = parsed.RootElement;
                foreach (string keyword in ReplySchemaFormat.UnsupportedKeywords)
                {
                    Assert.DoesNotContain("\"" + keyword + "\"", schema, StringComparison.Ordinal);
                }

                Assert.Equal("object", root.GetProperty("type").GetString());
                Assert.False(root.GetProperty("additionalProperties").GetBoolean());
                Assert.Equal(7, root.GetProperty("required").GetArrayLength());
                Assert.True(root.TryGetProperty("$defs", out JsonElement _));
            }
        }

        /// <summary>
        /// Proves the Retry-After reader accepts a delta and an HTTP date, and never returns a negative wait.
        /// </summary>
        [Fact]
        public void RetryAfter_ReadsDeltaAndDate_AndNeverGoesNegative()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 11, 12, 12, 0, 0, TimeSpan.Zero);

            Assert.Null(RetryAfterRecorder.Read(null, now));
            Assert.Equal(TimeSpan.FromSeconds(7), RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(7)), now));
            Assert.Equal(TimeSpan.FromSeconds(5), RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(5)), now));
            Assert.Equal(TimeSpan.Zero, RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(-5)), now));
        }

        /// <summary>
        /// Proves the adapter's reply flows through the core parser into a verified language answer.
        /// </summary>
        [Fact]
        public async Task Success_FlowsThroughTheCoreParser_IntoAnAnswer()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success(TestKit.ValidReply));

            Answer answer = await Reasoner(model).Ask(TestKit.AbortionViolatesLove(), CancellationToken.None);

            Assert.Equal(TruthValue.True, answer.Truth);
            Assert.Equal(AnswerSource.Language, answer.Provenance.Source);
            Assert.Single(handler.Requests);
        }

        /// <summary>
        /// Proves one Complete call is one GenerateContent request carrying the prompt, the system instruction, the token
        /// limit, the JSON response type and the core schema, authenticated with the configured key.
        /// </summary>
        [Fact]
        public async Task Success_ReturnsTheReplyText_FromOneStructuredOutputCall()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success(TestKit.ValidReply));

            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Single(handler.Requests);
            HttpRequestMessage request = handler.Requests[0];
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.NotNull(request.RequestUri);
            Assert.Equal("generativelanguage.googleapis.com", request.RequestUri.Host);
            Assert.EndsWith("/models/" + TestKit.ModelId + ":generateContent", request.RequestUri.AbsolutePath, StringComparison.Ordinal);
            Assert.True(request.Headers.TryGetValues("x-goog-api-key", out IEnumerable<string>? keyValues));
            Assert.Equal(new[] { TestKit.ApiKey }, keyValues);
            using (JsonDocument body = JsonDocument.Parse(handler.Bodies[0]))
            {
                JsonElement root = body.RootElement;
                Assert.Equal("the prompt", root.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());
                Assert.Equal(GeminiLanguageModel.SystemInstruction, root.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
                JsonElement generation = root.GetProperty("generationConfig");
                Assert.Equal(4096, generation.GetProperty("maxOutputTokens").GetInt32());
                Assert.Equal("application/json", generation.GetProperty("responseMimeType").GetString());
                Assert.True(generation.GetProperty("responseJsonSchema").TryGetProperty("properties", out JsonElement properties));
                Assert.Equal(JsonValueKind.Object, properties.ValueKind);
            }

            Assert.DoesNotContain("\"minimum\"", handler.Bodies[0], StringComparison.Ordinal);
            Assert.DoesNotContain("\"minLength\"", handler.Bodies[0], StringComparison.Ordinal);
            Assert.Equal("gemini/" + TestKit.ModelId, model.Name);
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves 429, 408 and 5xx replies are retried up to MaxAttempts and then raised as GeminiTransientException
        /// with one Warning per retry and one Error at the end.
        /// </summary>
        [Theory]
        [InlineData(429, "RESOURCE_EXHAUSTED")]
        [InlineData(500, "INTERNAL")]
        [InlineData(503, "UNAVAILABLE")]
        [InlineData(408, "DEADLINE_EXCEEDED")]
        public async Task TransientErrors_AreBounded_ThenRaisedAsTransient(int status, string statusName)
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(
                () => TestKit.Error(status, statusName, "try later"),
                () => TestKit.Error(status, statusName, "try later"),
                () => TestKit.Error(status, statusName, "try later"));

            GeminiTransientException failed = await Assert.ThrowsAsync<GeminiTransientException>(() => model.Complete("the prompt", CancellationToken.None));

            Assert.Equal(3, failed.Attempts);
            Assert.NotNull(failed.InnerException);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(2, logger.Entries.Count(e => e.messageType == MessageType.Warning));
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Error && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves one adapter serves two calls in a row, so the shared HttpClient is not disposed between calls.
        /// </summary>
        [Fact]
        public async Task TwoCalls_OnOneAdapter_BothSucceed()
        {
            (GeminiLanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(
                () => TestKit.Success(TestKit.ValidReply),
                () => TestKit.Success(TestKit.ValidReply));

            string first = await model.Complete("first prompt", CancellationToken.None);
            string second = await model.Complete("second prompt", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, first);
            Assert.Equal(TestKit.ValidReply, second);
            Assert.Equal(2, handler.Requests.Count);
        }

        private static void AssertKeyNeverLogged(LogStoreCapture logger)
        {
            foreach (LogMessage log in logger.Entries)
            {
                // The message carries the full exception text, so this covers the exception too.
                Assert.DoesNotContain(TestKit.ApiKey, log.Message, StringComparison.Ordinal);
            }
        }
        private static (GeminiLanguageModel Model, RecordedHandler Handler, LogStoreCapture Logger) Build(params Func<HttpResponseMessage>[] responses)
        {
            return Build(new RecordedHandler(responses), TestKit.Options());
        }

        private static (GeminiLanguageModel Model, RecordedHandler Handler, LogStoreCapture Logger) Build(RecordedHandler handler, GeminiLanguageModelOptions options)
        {
            LogStoreCapture logger = LogStoreCapture.Start();
            GeminiLanguageModel model = new GeminiLanguageModel(handler, options);
            return (model, handler, logger);
        }

        private static LanguageReasoner Reasoner(ILanguageModel model)
        {
            return new LanguageReasoner(model, new InterpretationParser(), TimeProvider.System);
        }

        private static void Remove(JsonNode node, string name)
        {
            JsonObject? obj = node as JsonObject;
            if (obj != null)
            {
                obj.Remove(name);
                foreach (JsonNode child in obj.Select(p => p.Value).OfType<JsonNode>().ToList())
                {
                    Remove(child, name);
                }

                return;
            }

            JsonArray? array = node as JsonArray;
            if (array != null)
            {
                foreach (JsonNode child in array.OfType<JsonNode>().ToList())
                {
                    Remove(child, name);
                }
            }
        }

        // The SDK adds a propertyOrdering array to every sent schema, so the comparison ignores it.
        private static JsonNode WithoutPropertyOrdering(JsonNode node)
        {
            JsonNode clone = node.DeepClone();
            Remove(clone, "propertyOrdering");
            return clone;
        }
    }
}
