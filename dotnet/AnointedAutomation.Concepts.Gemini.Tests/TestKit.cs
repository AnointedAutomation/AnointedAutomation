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

namespace AnointedAutomation.Concepts.Gemini.Tests
{
    internal static partial class TestKit
    {
        public const string ApiKey = "gemini-test-key-never-logged";

        public static Query AbortionViolatesLove()
        {
            return new Query(
                new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")),
                new List<Circumstance>());
        }

        /// <summary>
        /// A recorded safety-blocked reply that carries no candidate and therefore no text.
        /// </summary>
        public static HttpResponseMessage Blocked()
        {
            return Json(HttpStatusCode.OK, "{\"promptFeedback\":{\"blockReason\":\"SAFETY\"}}");
        }

        /// <summary>
        /// A recorded Google API error body.
        /// </summary>
        public static HttpResponseMessage Error(int status, string statusName, string message)
        {
            string body = JsonSerializer.Serialize(new { error = new { code = status, message, status = statusName } });
            return Json((HttpStatusCode)status, body);
        }

        public static GeminiLanguageModelOptions Options()
        {
            return new GeminiLanguageModelOptions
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
                modelVersion = ProviderFixture.ModelId,
                responseId = "r1",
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
