// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using ConscienceEngine = AnointedAutomation.Concepts.Conscience.Conscience;
using ConscienceAction = AnointedAutomation.Concepts.Conscience.ConscienceAction;
using ConscienceResult = AnointedAutomation.Concepts.Conscience.ConscienceResult;
using ConscienceJson = AnointedAutomation.Concepts.Conscience.ConscienceJson;
using AnointedAutomation.Concepts.Gemini;
using AnointedAutomation.Concepts.OpenAI;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// The HTTP interface over the conscience engine: one route, <c>POST /conscience/check</c>, that reads
    /// the shared action JSON from the body and returns the shared result JSON.
    /// </summary>
    public static class HttpEndpoint
    {
        /// <summary>The route of the conscience check endpoint.</summary>
        public const string Route = "/conscience/check";

        private const string RouteField = "route";

        /// <summary>The model and interpretation failures answered with HTTP 500; any other exception propagates.</summary>
        private static readonly Type[] CheckFailures = new[]
        {
            typeof(InterpretationRejectedException),
            typeof(AnthropicTransientException),
            typeof(AnthropicConfigurationException),
            typeof(OpenAITransientException),
            typeof(OpenAIConfigurationException),
            typeof(GeminiTransientException),
            typeof(GeminiConfigurationException)
        };

        /// <summary>The transport and state failures around a check answered with HTTP 500; any other exception propagates.</summary>
        private static readonly Type[] TransportFailures = new[]
        {
            typeof(InvalidOperationException),
            typeof(TimeoutException),
            typeof(HttpRequestException),
            typeof(TaskCanceledException)
        };

        /// <summary>
        /// Maps <c>POST /conscience/check</c> on the application. A valid action returns 200 with the
        /// result JSON; an action that fails validation returns 400 with an error JSON object.
        /// </summary>
        /// <param name="app">The web application. Not null.</param>
        /// <param name="conscience">The conscience engine. Not null.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Map(WebApplication app, ConscienceEngine conscience)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }

            if (conscience == null)
            {
                throw new ArgumentNullException(nameof(conscience));
            }

            app.MapPost(Route, (HttpContext context) => Handle(context, conscience));
        }

        private static async Task CheckAndWrite(HttpContext context, ConscienceEngine conscience, ConscienceAction action)
        {
            try
            {
                ConscienceResult result = await conscience.Check(action, context.RequestAborted).ConfigureAwait(false);
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(ConscienceJson.WriteResult(result), context.RequestAborted).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsCheckFailure(ex))
            {
                LogMessage.Error("HttpEndpoint: the conscience check did not complete.", ex, (RouteField, Route));
                await WriteFailure(context).ConfigureAwait(false);
            }
        }

        private static async Task Handle(HttpContext context, ConscienceEngine conscience)
        {
            string body;
            using (StreamReader reader = new StreamReader(context.Request.Body))
            {
                body = await reader.ReadToEndAsync(context.RequestAborted).ConfigureAwait(false);
            }

            try
            {
                ConscienceAction action = ConscienceJson.ReadAction(body);
                await CheckAndWrite(context, conscience, action).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("HttpEndpoint: the action body failed validation.", ex, (RouteField, Route));
                await SendErrorReply(context, "The action body is invalid.", context.RequestAborted).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("HttpEndpoint: the action body is malformed JSON.", ex, (RouteField, Route));
                await SendErrorReply(context, "The request body is not valid JSON.", context.RequestAborted).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsTransportFailure(ex))
            {
                LogMessage.Error("HttpEndpoint: the conscience check did not complete.", ex, (RouteField, Route));
                await WriteFailure(context).ConfigureAwait(false);
            }
        }

        private static bool IsCheckFailure(Exception ex)
        {
            return Array.Exists(CheckFailures, type => type.IsInstanceOfType(ex));
        }

        private static bool IsTransportFailure(Exception ex)
        {
            return Array.Exists(TransportFailures, type => type.IsInstanceOfType(ex));
        }

        private static async Task SendErrorReply(HttpContext context, string message, CancellationToken ct)
        {
            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";
            string encoded = JsonSerializer.Serialize(message);
            await context.Response.WriteAsync("{\"error\":" + encoded + "}", ct).ConfigureAwait(false);
        }

        private static async Task WriteFailure(HttpContext context)
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"error\":\"The conscience check failed.\"}", context.RequestAborted).ConfigureAwait(false);
        }
    }
}
