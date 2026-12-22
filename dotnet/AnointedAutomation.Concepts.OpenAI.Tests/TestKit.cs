// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Testing.Providers;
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
    internal static partial class TestKit
    {
        public const string ApiKey = "sk-openai-test-key-never-logged";

        public static Query AbortionViolatesLove()
        {
            return new Query(
                new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")),
                new List<Circumstance>());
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

        public static OpenAILanguageModelOptions Options()
        {
            return new OpenAILanguageModelOptions
            {
                ApiKey = ApiKey,
                Model = ProviderFixture.ModelId,
                MaxTokens = 4096,
                TimeoutSeconds = 30,
                MaxAttempts = 3,
                RetryBaseDelayMilliseconds = 1,
            };
        }

        /// <summary>
        /// A recorded Chat Completions success body that refused: no content, only the refusal text.
        /// </summary>
        public static HttpResponseMessage Refusal(string refusalText)
        {
            return Completion(null, refusalText);
        }

        /// <summary>
        /// A recorded Chat Completions success body whose single message carries <paramref name="text"/>.
        /// </summary>
        public static HttpResponseMessage Success(string text)
        {
            return Completion(text, null);
        }

        private static HttpResponseMessage Completion(string? text, string? refusal)
        {
            string body = JsonSerializer.Serialize(new
            {
                id = "chatcmpl-1",
                @object = "chat.completion",
                created = 1,
                model = ProviderFixture.ModelId,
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
}
