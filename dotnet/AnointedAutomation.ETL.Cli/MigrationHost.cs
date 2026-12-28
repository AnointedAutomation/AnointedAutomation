// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// Maps the secure, loopback-only migration host contract used by graphical clients.
    /// </summary>
    public static class MigrationHost
    {
        /// <summary>Maps the host endpoints.</summary>
        /// <param name="app">The web application.</param>
        /// <param name="engine">The migration engine.</param>
        /// <param name="options">The host options.</param>
        public static void Map(WebApplication app, MigrationEngine engine, MigrationHostOptions options)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }

            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            app.Use(async (context, next) => await AuthorizeAsync(context, next, options).ConfigureAwait(false));
            app.MapPost("/migration/plan/validate", async (HttpContext context) => await ValidatePlanAsync(context, options).ConfigureAwait(false));
            app.MapPost("/migration/jobs", async (HttpContext context) => await CreateJobAsync(context, engine, options).ConfigureAwait(false));
            app.MapPost("/migration/jobs/{runId}/apply", async (HttpContext context, string runId) => await ApplyJobAsync(context, engine, options, runId).ConfigureAwait(false));
            app.MapGet("/migration/jobs/{runId}/status", async (HttpContext context, string runId) => await GetStatusAsync(context, engine, runId).ConfigureAwait(false));
            app.MapPost("/migration/jobs/{runId}/cancel", async (HttpContext context, string runId) => await CancelJobAsync(context, engine, runId).ConfigureAwait(false));
        }

        private static async Task ApplyJobAsync(HttpContext context, MigrationEngine engine, MigrationHostOptions options, string runId)
        {
            string body = await ReadBodyAsync(context).ConfigureAwait(false);
            try
            {
                (MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode) = ParseApplyRequest(body);
                if (!ArePathsAllowed(plan, options))
                {
                    await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                    return;
                }

                MigrationJob job = engine.StartApply(runId, plan, approvedDigest, approvedTarget, approvedMode);
                await WriteJsonAsync(context, StatusCodes.Status202Accepted, job).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationHost: apply failed.", ex, ("runId", runId));
                await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "An error occurred during the apply operation." }).ConfigureAwait(false);
            }
        }

        private static bool ArePathsAllowed(MigrationPlan plan, MigrationHostOptions options)
        {
            return PathSecurity.IsAllowed(plan.SourcePath, options.AllowedPaths)
                && PathSecurity.IsAllowed(plan.TargetPath, options.AllowedPaths);
        }

        private static async Task AuthorizeAsync(HttpContext context, RequestDelegate next, MigrationHostOptions options)
        {
            if (!IsLoopback(context))
            {
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "Forbidden").ConfigureAwait(false);
                return;
            }

            string origin = context.Request.Headers.Origin.ToString();
            if (!string.IsNullOrEmpty(origin) && !options.AllowedOrigins.Contains(origin))
            {
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "Invalid origin").ConfigureAwait(false);
                return;
            }

            string host = context.Request.Host.Host;
            if (options.AllowedHosts.Count > 0 && !options.AllowedHosts.Contains(host))
            {
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "Invalid host").ConfigureAwait(false);
                return;
            }

            if (!IsValidSession(context, options))
            {
                await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, "Invalid session").ConfigureAwait(false);
                return;
            }

            await next(context).ConfigureAwait(false);
        }

        private static async Task CancelJobAsync(HttpContext context, MigrationEngine engine, string runId)
        {
            try
            {
                engine.Cancel(runId);
                await WriteJsonAsync(context, StatusCodes.Status200OK, new { status = "cancelled", runId }).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationHost: cancel failed.", ex, ("runId", runId));
                await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "An error occurred while cancelling the job." }).ConfigureAwait(false);
            }
        }

        private static async Task CreateJobAsync(HttpContext context, MigrationEngine engine, MigrationHostOptions options)
        {
            string body = await ReadBodyAsync(context).ConfigureAwait(false);
            string runId = Guid.NewGuid().ToString("N");
            try
            {
                MigrationPlan plan = ParsePlan(body);
                if (!ArePathsAllowed(plan, options))
                {
                    await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                    return;
                }

                MigrationJob job = new MigrationJob
                {
                    RunId = runId,
                    PlanDigest = plan.ComputeDigest(),
                    PlanPath = plan.SourcePath,
                    Status = MigrationJobStatus.Pending,
                    SourceChecksum = MigrationEngine.ComputeChecksum(plan.SourcePath),
                };
                engine.StoreJob(job);
                await WriteJsonAsync(context, StatusCodes.Status200OK, new { runId, digest = job.PlanDigest }).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationHost: job creation failed.", ex, ("runId", runId));
                await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "An error occurred while creating the job." }).ConfigureAwait(false);
            }
        }

        private static async Task GetStatusAsync(HttpContext context, MigrationEngine engine, string runId)
        {
            try
            {
                MigrationJob job = engine.Status(runId);
                await WriteJsonAsync(context, StatusCodes.Status200OK, job).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationHost: status failed.", ex, ("runId", runId));
                await WriteJsonAsync(context, StatusCodes.Status404NotFound, new { error = "An error occurred while retrieving the job status." }).ConfigureAwait(false);
            }
        }

        private static bool IsHandled(Exception ex)
        {
            return ex is InvalidOperationException
                || ex is ArgumentException
                || ex is JsonException
                || ex is FormatException
                || ex is IOException
                || ex is UnauthorizedAccessException;
        }

        private static bool IsLoopback(HttpContext context)
        {
            System.Net.IPAddress? ip = context.Connection.RemoteIpAddress;
            if (ip == null)
            {
                return false;
            }

            return System.Net.IPAddress.IsLoopback(ip);
        }

        private static bool IsValidSession(HttpContext context, MigrationHostOptions options)
        {
            string secret = context.Request.Headers["X-Migration-Session"].ToString();
            byte[] secretBytes = System.Text.Encoding.UTF8.GetBytes(secret);
            byte[] expectedBytes = System.Text.Encoding.UTF8.GetBytes(options.SessionSecret);
            return expectedBytes.Length > 0
                && secretBytes.Length == expectedBytes.Length
                && CryptographicOperations.FixedTimeEquals(secretBytes, expectedBytes);
        }

        private static (MigrationPlan Plan, string ApprovedDigest, string ApprovedTarget, string ApprovedMode) ParseApplyRequest(string body)
        {
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                string approvedDigest = ReadRequiredString(document.RootElement, "approvedDigest");
                string approvedTarget = ReadRequiredString(document.RootElement, "approvedTarget");
                string approvedMode = ReadRequiredString(document.RootElement, "approvedMode");
                MigrationPlan plan = ParsePlan(document.RootElement.GetProperty("plan").GetRawText());
                return (plan, approvedDigest, approvedTarget, approvedMode);
            }
        }

        private static MigrationPlan ParsePlan(string body)
        {
            MigrationPlan? planValue = JsonSerializer.Deserialize<MigrationPlan>(body);
            if (planValue == null)
            {
                throw new InvalidOperationException("Invalid plan.");
            }

            return planValue;
        }

        private static async Task<string> ReadBodyAsync(HttpContext context)
        {
            using (StreamReader reader = new StreamReader(context.Request.Body))
            {
                return await reader.ReadToEndAsync(context.RequestAborted).ConfigureAwait(false);
            }
        }

        private static string ReadRequiredString(JsonElement element, string name)
        {
            JsonElement property = element.GetProperty(name);
            string? value = property.GetString();
            if (value == null)
            {
                throw new InvalidOperationException(name + " is required.");
            }

            return value;
        }

        private static async Task ValidatePlanAsync(HttpContext context, MigrationHostOptions options)
        {
            string body = await ReadBodyAsync(context).ConfigureAwait(false);
            try
            {
                MigrationPlan plan = ParsePlan(body);
                if (!ArePathsAllowed(plan, options))
                {
                    await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                    return;
                }

                string digest = MigrationEngine.Plan(plan);
                await WriteJsonAsync(context, StatusCodes.Status200OK, new { digest }).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationHost: plan/validate failed.", ex, ("bodyLength", body.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "An error occurred while processing the plan." }).ConfigureAwait(false);
            }
        }

        private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
        {
            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsync(message, context.RequestAborted).ConfigureAwait(false);
        }

        private static async Task WriteJsonAsync(HttpContext context, int statusCode, object payload)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload), context.RequestAborted).ConfigureAwait(false);
        }
    }
}
