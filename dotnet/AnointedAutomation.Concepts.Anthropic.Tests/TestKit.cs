// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Anthropic.Tests
{
    internal static partial class TestKit
    {
        public const string ApiKey = "sk-ant-test-key-never-logged";
        public const string ModelId = "claude-opus-5-5";

        public static Query AbortionViolatesLove()
        {
            return new Query(
                new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")),
                new List<Circumstance>());
        }

        /// <summary>
        /// A recorded Messages API error body.
        /// </summary>
        public static HttpResponseMessage Error(int status, string type, string message)
        {
            string body = JsonSerializer.Serialize(new { type = "error", error = new { type, message }, request_id = "req_recorded_01" });
            return Json((HttpStatusCode)status, body);
        }

        /// <summary>
        /// A recorded Messages API success body whose single text block carries <paramref name="text"/>.
        /// </summary>
        public static HttpResponseMessage Message(string text)
        {
            string body = JsonSerializer.Serialize(new
            {
                id = "msg_recorded_01",
                type = "message",
                role = "assistant",
                model = ModelId,
                content = new object[] { new { type = "text", text, citations = (object?)null } },
                stop_reason = "end_turn",
                stop_sequence = (string?)null,
                stop_details = (object?)null,
                container = (object?)null,
                usage = new { input_tokens = 812, output_tokens = 164, cache_creation_input_tokens = 0, cache_read_input_tokens = 0, server_tool_use = (object?)null, service_tier = "standard" },
            });
            return Json(HttpStatusCode.OK, body);
        }

        public static AnthropicLanguageModelOptions Options()
        {
            return new AnthropicLanguageModelOptions
            {
                ApiKey = ApiKey,
                Model = ModelId,
                MaxTokens = 4096,
                TimeoutSeconds = 30,
                MaxAttempts = 3,
                RetryBaseDelayMilliseconds = 1,
            };
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body)
        {
            HttpResponseMessage response = new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            response.Headers.Add("request-id", "req_recorded_01");
            return response;
        }
    }
}
