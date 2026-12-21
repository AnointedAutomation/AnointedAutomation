// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Concepts.OpenAI.Tests
{
    public class OpenAILanguageModelTests
    {

        /// <summary>
        /// Proves that 401 and 403 raise a configuration exception at once, log it at Critical and never leak the key.
        /// </summary>
        [Theory]
        [InlineData(401, "invalid_api_key")]
        [InlineData(403, "permission_denied")]
        public async Task AuthErrors_RaiseConfiguration_WithoutRetrying(int status, string type)
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Error(status, type, "invalid key"));

            // Act
            OpenAIConfigurationException failed = await Assert.ThrowsAsync<OpenAIConfigurationException>(() => model.Complete("the prompt", CancellationToken.None));

            // Assert
            Assert.NotNull(failed.InnerException);
            Assert.Single(handler.Requests);
            Assert.Single(logger.Entries, e => e.messageType == MessageType.Critical);
            Assert.DoesNotContain(TestKit.ApiKey, failed.Message, StringComparison.Ordinal);
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves that a non-retryable 400 is logged at Error and the original SDK exception is rethrown once.
        /// </summary>
        [Fact]
        public async Task BadRequest_IsLoggedAndRethrown_WithoutRetrying()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Error(400, "invalid_request_error", "bad schema"));

            // Act
            ClientResultException failed = await Assert.ThrowsAsync<ClientResultException>(() => model.Complete("the prompt", CancellationToken.None));

            // Assert
            Assert.Equal(400, failed.Status);
            Assert.Single(handler.Requests);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Error && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a null or blank caller schema is rejected before any request is sent.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public async Task CallerSchema_Blank_IsRejected_BeforeAnyCall(string? replySchema)
        {
            // Arrange
            dynamic? blank = replySchema;
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success("{}"));

            // Act
            Func<Task> complete = () => model.Complete("prompt", blank, CancellationToken.None);

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(complete);
            Assert.Empty(handler.Requests);
        }

        /// <summary>
        /// Proves that a caller schema is converted once and sent instead of the core schema.
        /// </summary>
        [Fact]
        public async Task CallerSchema_IsSentInsteadOfTheCoreSchema()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success("{}"), () => TestKit.Success("{}"));
            string expected = ReplySchemaFormat.Create(FreeTextPromptComposer.ReplySchema);

            // Act
            await model.Complete("free text", FreeTextPromptComposer.ReplySchema, CancellationToken.None);
            await model.Complete("free text again", FreeTextPromptComposer.ReplySchema, CancellationToken.None);

            // Assert
            Assert.Equal(2, handler.Requests.Count);
            foreach (string sent in handler.Bodies)
            {
                using (JsonDocument body = JsonDocument.Parse(sent))
                {
                    JsonElement schema = body.RootElement.GetProperty("response_format").GetProperty("json_schema").GetProperty("schema");
                    Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(schema.GetRawText())));
                    Assert.Equal(5, schema.GetProperty("required").GetArrayLength());
                    Assert.True(schema.GetProperty("properties").TryGetProperty("originalLanguageWords", out JsonElement _));
                }
            }

            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves that a caller's cancellation propagates quietly without a retry or an error log entry.
        /// </summary>
        [Fact]
        public async Task Cancellation_IsNotRetried()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success(TestKit.ValidReply));
            using (CancellationTokenSource cancelled = new CancellationTokenSource())
            {
                await cancelled.CancelAsync();

                // Act
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => model.Complete("the prompt", cancelled.Token));
            }

            // Assert
            Assert.True(handler.Requests.Count <= 1);
            Assert.DoesNotContain(logger.Entries, e => e.messageType == MessageType.Warning || e.messageType == MessageType.Error);
        }

        /// <summary>
        /// Proves that the SDK's per-call timeout is retried instead of surfacing as a cancellation.
        /// </summary>
        [Fact]
        public async Task ClientTimeout_IsRetried_ThenSucceeds()
        {
            // Arrange
            OpenAILanguageModelOptions options = TestKit.Options();
            options.TimeoutSeconds = 1;
            RecordedHandler handler = RecordedHandler.Steps(
                async ct =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
                    throw new InvalidOperationException("The SDK timeout should have cancelled this call.");
                },
                _ => Task.FromResult(TestKit.Success(TestKit.ValidReply)));
            (OpenAILanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, options);

            // Act
            string reply = await model.Complete("the prompt", CancellationToken.None);

            // Assert
            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Single(logger.Entries, e => e.messageType == MessageType.Warning);
        }

        /// <summary>
        /// Proves that an empty prompt is rejected before any request is sent.
        /// </summary>
        [Fact]
        public async Task EmptyPrompt_IsRejected_BeforeAnyCall()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build();

            // Act
            Task complete = model.Complete(" ", CancellationToken.None);

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(() => complete);
            Assert.Empty(handler.Requests);
        }

        /// <summary>
        /// Proves that a reply that is not the schema JSON is rejected by the core parser, not accepted.
        /// </summary>
        [Fact]
        public async Task MalformedReply_IsRejectedByTheCoreParser()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success("Sure! Here is my answer: it is wrong."));

            // Act
            Task ask = Reasoner(model).Ask(TestKit.AbortionViolatesLove(), CancellationToken.None);

            // Assert
            await Assert.ThrowsAsync<InterpretationRejected>(() => ask);
            Assert.Single(handler.Requests);
        }

        /// <summary>
        /// Proves that MaxAttempts above the limit is rejected.
        /// </summary>
        [Fact]
        public void MaxAttempts_AboveTheLimit_IsRejected()
        {
            // Arrange
            OpenAILanguageModelOptions options = TestKit.Options();
            options.MaxAttempts = OpenAILanguageModelOptions.MaxAttemptsLimit + 1;

            // Act
            Action validate = options.ThrowIfInvalid;

            // Assert
            Assert.Throws<OpenAIConfigurationException>(validate);
        }

        /// <summary>
        /// Proves that every required setting is validated, the failure names it and never includes the key.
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
            // Arrange
            OpenAILanguageModelOptions options = TestKit.Options();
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

            // Act
            OpenAIConfigurationException failed = Assert.Throws<OpenAIConfigurationException>(() => new OpenAILanguageModel(new RecordedHandler(), options));

            // Assert
            Assert.Contains(setting, failed.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(TestKit.ApiKey, failed.Message, StringComparison.Ordinal);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Critical && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a network failure is retried up to MaxAttempts and then raised as OpenAITransientException.
        /// </summary>
        [Fact]
        public async Task NetworkErrors_AreRetried_ThenRaisedAsTransient()
        {
            // Arrange
            RecordedHandler handler = RecordedHandler.Steps(
                _ => throw new HttpRequestException("connection reset"),
                _ => throw new HttpRequestException("connection reset"),
                _ => throw new HttpRequestException("connection reset"));
            (OpenAILanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, TestKit.Options());

            // Act
            OpenAITransientException failed = await Assert.ThrowsAsync<OpenAITransientException>(() => model.Complete("the prompt", CancellationToken.None));

            // Assert
            Assert.Equal(3, failed.Attempts);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(2, logger.Entries.Count(e => e.messageType == MessageType.Warning));
        }

        /// <summary>
        /// Proves that a Retry-After header wins over the much larger local backoff.
        /// </summary>
        [Fact]
        public async Task RateLimited_HonorsRetryAfter_OverTheLocalBackoff()
        {
            // Arrange
            OpenAILanguageModelOptions options = TestKit.Options();
            options.RetryBaseDelayMilliseconds = 25000;
            RecordedHandler handler = new RecordedHandler(
                () =>
                {
                    HttpResponseMessage limited = TestKit.Error(429, "rate_limit_exceeded", "slow down");
                    limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
                    return limited;
                },
                () => TestKit.Success(TestKit.ValidReply));
            (OpenAILanguageModel model, RecordedHandler _, LogStoreCapture logger) = Build(handler, options);

            // Act
            string reply = await model.Complete("the prompt", CancellationToken.None);

            // Assert
            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.Message != null && e.Message.Contains("retrying in 0 ms", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a 429 is retried with backoff and the next success is returned.
        /// </summary>
        [Fact]
        public async Task RateLimited_RetriesWithBackoff_ThenSucceeds()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(
                () => TestKit.Error(429, "rate_limit_exceeded", "slow down"),
                () => TestKit.Success(TestKit.ValidReply));

            // Act
            string reply = await model.Complete("the prompt", CancellationToken.None);

            // Assert
            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.ExceptionType != null && e.Message != null && e.Message.Contains("429", StringComparison.Ordinal));
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves that a refusal is logged as a Warning with the completion id but not the refusal text, and that
        /// Complete returns the empty text the parser will reject.
        /// </summary>
        [Fact]
        public async Task Refusal_IsLoggedAsWarning_WithoutTheRefusalText_AndReturnsEmptyText()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Refusal("I cannot help with that secret-refusal-text"));

            // Act
            string reply = await model.Complete("the prompt", CancellationToken.None);

            // Assert
            Assert.Equal(string.Empty, reply);
            Assert.Single(handler.Requests);
            LogMessage warning = Assert.Single(logger.Entries, e => e.messageType == MessageType.Warning && e.Message != null && e.Message.Contains("refused", StringComparison.Ordinal));
            Assert.Contains("chatcmpl-1", warning.Message, StringComparison.Ordinal);
            foreach (LogMessage log in logger.Entries)
            {
                Assert.DoesNotContain("secret-refusal-text", log.Message, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves that only the numeric and length bound keywords are stripped from the core reply schema.
        /// </summary>
        [Fact]
        public void ReplySchema_DropsOnlyUnsupportedKeywords()
        {
            // Arrange
            string json = ReplySchemaFormat.Create();

            // Act
            using (JsonDocument parsed = JsonDocument.Parse(json))
            {
                JsonElement schema = parsed.RootElement;

                // Assert
                foreach (string keyword in ReplySchemaFormat.UnsupportedKeywords)
                {
                    Assert.DoesNotContain("\"" + keyword + "\"", json, StringComparison.Ordinal);
                }

                Assert.Equal("object", schema.GetProperty("type").GetString());
                Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
                Assert.Equal(7, schema.GetProperty("required").GetArrayLength());
                Assert.True(schema.TryGetProperty("$defs", out JsonElement _));
            }
        }

        /// <summary>
        /// Proves that every object in both core schemas is closed with additionalProperties false and requires all of
        /// its properties, which OpenAI strict structured outputs demand.
        /// </summary>
        [Fact]
        public void ReplySchema_EveryObjectIsClosedAndRequiresEveryProperty()
        {
            // Arrange
            string core = ReplySchemaFormat.Create();
            string freeText = ReplySchemaFormat.Create(FreeTextPromptComposer.ReplySchema);
            int checkedObjects = 0;

            // Act
            using (JsonDocument coreDocument = JsonDocument.Parse(core))
            using (JsonDocument freeTextDocument = JsonDocument.Parse(freeText))
            {
                checkedObjects += CountClosedObjects(coreDocument.RootElement);
                checkedObjects += CountClosedObjects(freeTextDocument.RootElement);
            }

            // Assert
            Assert.True(checkedObjects > 0);
        }

        /// <summary>
        /// Proves that Retry-After reads both the delta and the date form and never returns a negative delay.
        /// </summary>
        [Fact]
        public void RetryAfter_ReadsDeltaAndDate_AndNeverGoesNegative()
        {
            // Arrange
            DateTimeOffset now = new DateTimeOffset(2026, 11, 12, 12, 0, 0, TimeSpan.Zero);

            // Act
            TimeSpan? missing = RetryAfterRecorder.Read(null, now);
            TimeSpan? delta = RetryAfterRecorder.Read(new RetryConditionHeaderValue(TimeSpan.FromSeconds(7)), now);
            TimeSpan? date = RetryAfterRecorder.Read(new RetryConditionHeaderValue(now.AddSeconds(5)), now);
            TimeSpan? past = RetryAfterRecorder.Read(new RetryConditionHeaderValue(now.AddSeconds(-5)), now);

            // Assert
            Assert.Null(missing);
            Assert.Equal(TimeSpan.FromSeconds(7), delta);
            Assert.Equal(TimeSpan.FromSeconds(5), date);
            Assert.Equal(TimeSpan.Zero, past);
        }

        /// <summary>
        /// Proves that a successful reply flows through the core parser into a language-sourced answer.
        /// </summary>
        [Fact]
        public async Task Success_FlowsThroughTheCoreParser_IntoAnAnswer()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture _) = Build(() => TestKit.Success(TestKit.ValidReply));

            // Act
            Answer answer = await Reasoner(model).Ask(TestKit.AbortionViolatesLove(), CancellationToken.None);

            // Assert
            Assert.Equal(TruthValue.True, answer.Truth);
            Assert.Equal(AnswerSource.Language, answer.Provenance.Source);
            Assert.Single(handler.Requests);
        }

        /// <summary>
        /// Proves that one Complete call sends exactly one strictly structured Chat Completions request to OpenAI and
        /// returns the reply text untouched.
        /// </summary>
        [Fact]
        public async Task Success_ReturnsTheReplyText_FromOneStructuredOutputCall()
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(() => TestKit.Success(TestKit.ValidReply));

            // Act
            string reply = await model.Complete("the prompt", CancellationToken.None);

            // Assert
            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
            Uri? requestUri = handler.Requests[0].RequestUri;
            Assert.NotNull(requestUri);
            Assert.Equal("https://api.openai.com/v1/chat/completions", requestUri.ToString());
            AuthenticationHeaderValue? authorization = handler.Requests[0].Headers.Authorization;
            Assert.NotNull(authorization);
            Assert.Equal("Bearer " + TestKit.ApiKey, authorization.ToString());
            using (JsonDocument body = JsonDocument.Parse(handler.Bodies[0]))
            {
                JsonElement root = body.RootElement;
                Assert.Equal(TestKit.ModelId, root.GetProperty("model").GetString());
                Assert.Equal(4096, root.GetProperty("max_completion_tokens").GetInt32());
                Assert.Equal("system", root.GetProperty("messages")[0].GetProperty("role").GetString());
                Assert.Equal(OpenAILanguageModel.SystemInstruction, root.GetProperty("messages")[0].GetProperty("content").GetString());
                Assert.Equal("user", root.GetProperty("messages")[1].GetProperty("role").GetString());
                Assert.Equal("the prompt", root.GetProperty("messages")[1].GetProperty("content").GetString());
                JsonElement format = root.GetProperty("response_format");
                Assert.Equal("json_schema", format.GetProperty("type").GetString());
                Assert.Equal("reply", format.GetProperty("json_schema").GetProperty("name").GetString());
                Assert.True(format.GetProperty("json_schema").GetProperty("strict").GetBoolean());
                Assert.Equal(JsonValueKind.Object, format.GetProperty("json_schema").GetProperty("schema").GetProperty("properties").ValueKind);
            }

            Assert.Equal("openai/" + TestKit.ModelId, model.Name);
            AssertKeyNeverLogged(logger);
        }

        /// <summary>
        /// Proves that every transient status is retried exactly up to MaxAttempts and then raised as
        /// OpenAITransientException carrying the attempt count, with one Warning per retry and one Error at the end.
        /// </summary>
        [Theory]
        [InlineData(429, "rate_limit_exceeded")]
        [InlineData(500, "server_error")]
        [InlineData(503, "server_error")]
        [InlineData(408, "timeout")]
        public async Task TransientErrors_AreBounded_ThenRaisedAsTransient(int status, string type)
        {
            // Arrange
            (OpenAILanguageModel model, RecordedHandler handler, LogStoreCapture logger) = Build(
                () => TestKit.Error(status, type, "try later"),
                () => TestKit.Error(status, type, "try later"),
                () => TestKit.Error(status, type, "try later"));

            // Act
            OpenAITransientException failed = await Assert.ThrowsAsync<OpenAITransientException>(() => model.Complete("the prompt", CancellationToken.None));

            // Assert
            Assert.Equal(3, failed.Attempts);
            Assert.NotNull(failed.InnerException);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(2, logger.Entries.Count(e => e.messageType == MessageType.Warning));
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Error && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
            AssertKeyNeverLogged(logger);
        }

        private static void AssertKeyNeverLogged(LogStoreCapture logger)
        {
            foreach (LogMessage log in logger.Entries)
            {
                // The message carries the full exception text, so this covers the exception too.
                Assert.DoesNotContain(TestKit.ApiKey, log.Message, StringComparison.Ordinal);
            }
        }
        private static (OpenAILanguageModel Model, RecordedHandler Handler, LogStoreCapture Logger) Build(params Func<HttpResponseMessage>[] responses)
        {
            return Build(new RecordedHandler(responses), TestKit.Options());
        }

        private static (OpenAILanguageModel Model, RecordedHandler Handler, LogStoreCapture Logger) Build(RecordedHandler handler, OpenAILanguageModelOptions options)
        {
            LogStoreCapture logger = LogStoreCapture.Start();
            OpenAILanguageModel model = new OpenAILanguageModel(handler, options);
            return (model, handler, logger);
        }

        private static int CountClosedObjects(JsonElement element)
        {
            int found = 0;
            if (element.ValueKind == JsonValueKind.Object)
            {
                if (element.TryGetProperty("properties", out JsonElement properties))
                {
                    found++;
                    Assert.True(element.TryGetProperty("additionalProperties", out JsonElement additional), "An object with properties lacks additionalProperties.");
                    Assert.Equal(JsonValueKind.False, additional.ValueKind);
                    Assert.True(element.TryGetProperty("required", out JsonElement required), "An object with properties lacks required.");
                    List<string> requiredNames = new List<string>();
                    foreach (JsonElement requiredName in required.EnumerateArray())
                    {
                        string? name = requiredName.GetString();
                        Assert.NotNull(name);
                        requiredNames.Add(name);
                    }
                    foreach (JsonProperty property in properties.EnumerateObject())
                    {
                        Assert.Contains(property.Name, requiredNames);
                    }
                }

                foreach (JsonProperty child in element.EnumerateObject())
                {
                    found += CountClosedObjects(child.Value);
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement child in element.EnumerateArray())
                {
                    found += CountClosedObjects(child);
                }
            }

            return found;
        }

        private static LanguageReasoner Reasoner(ILanguageModel model)
        {
            return new LanguageReasoner(model, new InterpretationParser(), TimeProvider.System);
        }
    }
}
