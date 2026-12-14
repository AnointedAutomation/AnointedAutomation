// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Gemini.Tests
{
    internal static class TestKit
    {
        public const string ApiKey = "gemini-test-key-never-logged";
        public const string ModelId = "test-model";

        public const string ValidReply =
            "{\"classification\":[{\"kind\":\"Sin\",\"id\":\"Abortion\"}],\"truth\":\"true\",\"confidence\":0.9,"
            + "\"explanation\":\"Taking an unborn life sheds innocent blood, which God's love forbids.\","
            + "\"scripture\":[\"Jeremiah 1:5\"],\"sinIds\":[\"Abortion\"],\"assertions\":[]}";

        public static GeminiLanguageModelOptions Options()
        {
            return new GeminiLanguageModelOptions
            {
                ApiKey = ApiKey,
                Model = ModelId,
                MaxTokens = 4096,
                TimeoutSeconds = 30,
                MaxAttempts = 3,
                RetryBaseDelayMilliseconds = 1,
            };
        }

        public static Query AbortionViolatesLove()
        {
            return new Query(
                new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")),
                new List<Circumstance>());
        }

        /// <summary>
        /// A recorded GenerateContent success body whose single candidate text part carries <paramref name="text"/>.
        /// </summary>
        public static HttpResponseMessage Success(string text)
        {
            string body = JsonSerializer.Serialize(new
            {
                candidates = new object[]
                {
                    new
                    {
                        content = new { role = "model", parts = new object[] { new { text } } },
                        finishReason = "STOP",
                        index = 0,
                    },
                },
                usageMetadata = new { promptTokenCount = 1, candidatesTokenCount = 1, totalTokenCount = 2 },
                modelVersion = ModelId,
                responseId = "r1",
            });
            return Json(HttpStatusCode.OK, body);
        }

        /// <summary>
        /// A recorded Google API error body.
        /// </summary>
        public static HttpResponseMessage Error(int status, string statusName, string message)
        {
            string body = JsonSerializer.Serialize(new { error = new { code = status, message, status = statusName } });
            return Json((HttpStatusCode)status, body);
        }

        /// <summary>
        /// A recorded safety-blocked reply that carries no candidate and therefore no text.
        /// </summary>
        public static HttpResponseMessage Blocked()
        {
            return Json(HttpStatusCode.OK, "{\"promptFeedback\":{\"blockReason\":\"SAFETY\"}}");
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }

    /// <summary>
    /// Replays recorded responses in order and records every request. Never touches the network; an unexpected
    /// extra call fails the test.
    /// </summary>
    internal sealed class RecordedHandler : HttpMessageHandler
    {
        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> responses = new Queue<Func<CancellationToken, Task<HttpResponseMessage>>>();

        public RecordedHandler(params Func<HttpResponseMessage>[] responses)
        {
            foreach (Func<HttpResponseMessage> response in responses)
            {
                this.responses.Enqueue(_ => Task.FromResult(response()));
            }
        }

        /// <summary>
        /// A handler whose steps may throw or wait (for network failures and timeouts).
        /// </summary>
        public static RecordedHandler Steps(params Func<CancellationToken, Task<HttpResponseMessage>>[] steps)
        {
            RecordedHandler handler = new RecordedHandler();
            foreach (Func<CancellationToken, Task<HttpResponseMessage>> step in steps)
            {
                handler.responses.Enqueue(step);
            }

            return handler;
        }

        public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

        public List<string> Bodies { get; } = new List<string>();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            HttpContent content = request.Content ?? throw new InvalidOperationException("The adapter sent a request without a body.");
            Bodies.Add(await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            if (responses.Count == 0)
            {
                throw new InvalidOperationException("No recorded response left: the adapter made an unexpected call.");
            }

            return await responses.Dequeue()(cancellationToken).ConfigureAwait(false);
        }
    }
}
