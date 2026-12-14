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

namespace AnointedAutomation.Concepts.OpenAI.Tests
{
    internal static class TestKit
    {
        public const string ApiKey = "sk-openai-test-key-never-logged";
        public const string ModelId = "test-model";

        public const string ValidReply =
            "{\"classification\":[{\"kind\":\"Sin\",\"id\":\"Abortion\"}],\"truth\":\"true\",\"confidence\":0.9,"
            + "\"explanation\":\"Taking an unborn life sheds innocent blood, which God's love forbids.\","
            + "\"scripture\":[\"Jeremiah 1:5\"],\"sinIds\":[\"Abortion\"],\"assertions\":[]}";

        public static OpenAILanguageModelOptions Options()
        {
            return new OpenAILanguageModelOptions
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
        /// A recorded Chat Completions success body whose single message carries <paramref name="text"/>.
        /// </summary>
        public static HttpResponseMessage Success(string text)
        {
            return Completion(text, null);
        }

        /// <summary>
        /// A recorded Chat Completions success body that refused: no content, only the refusal text.
        /// </summary>
        public static HttpResponseMessage Refusal(string refusalText)
        {
            return Completion(null, refusalText);
        }

        /// <summary>
        /// A recorded Chat Completions error body.
        /// </summary>
        public static HttpResponseMessage Error(int status, string type, string message)
        {
            string body = JsonSerializer.Serialize(new
            {
                error = new { message, type, param = (string?)null, code = (string?)null },
            });
            return Json((HttpStatusCode)status, body);
        }

        private static HttpResponseMessage Completion(string? text, string? refusal)
        {
            string body = JsonSerializer.Serialize(new
            {
                id = "chatcmpl-1",
                @object = "chat.completion",
                created = 1,
                model = ModelId,
                choices = new object[]
                {
                    new
                    {
                        index = 0,
                        message = new { role = "assistant", content = text, refusal },
                        finish_reason = "stop",
                    },
                },
                usage = new { prompt_tokens = 1, completion_tokens = 1, total_tokens = 2 },
            });
            return Json(HttpStatusCode.OK, body);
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
