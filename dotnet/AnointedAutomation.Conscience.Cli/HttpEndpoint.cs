// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Optimization.Logging;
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

        /// <summary>
        /// Maps <c>POST /conscience/check</c> on the application. A valid action returns 200 with the
        /// result JSON; an action that fails validation returns 400 with an error JSON object.
        /// </summary>
        /// <param name="app">The web application. Not null.</param>
        /// <param name="conscience">The conscience engine. Not null.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Map(WebApplication app, Conscience conscience)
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

        private static async Task Handle(HttpContext context, Conscience conscience)
        {
            string body;
            using (StreamReader reader = new StreamReader(context.Request.Body))
            {
                body = await reader.ReadToEndAsync().ConfigureAwait(false);
            }

            try
            {
                ConscienceAction action = ConscienceJson.ReadAction(body);
                ConscienceResult result = await conscience.Check(action, context.RequestAborted).ConfigureAwait(false);
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(ConscienceJson.WriteResult(result)).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("HttpEndpoint: the action body failed validation.", ex, ("route", Route));
                await WriteError(context, ex.Message).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("HttpEndpoint: the action body is malformed JSON.", ex, ("route", Route));
                await WriteError(context, ex.Message).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogMessage.Error("HttpEndpoint: the conscience check did not complete.", ex, ("route", Route));
                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"error\":\"The conscience check failed.\"}").ConfigureAwait(false);
            }
        }

        private static async Task WriteError(HttpContext context, string message)
        {
            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";
            string encoded = JsonSerializer.Serialize(message);
            await context.Response.WriteAsync("{\"error\":" + encoded + "}").ConfigureAwait(false);
        }
    }
}
