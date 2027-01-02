// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// Maps the secure, loopback-only migration host contract used by graphical clients.
    /// </summary>
    public static class MigrationHost
    {
        private const string InvalidHostMessage = "Invalid host";
        private const string InvalidOriginMessage = "Invalid origin";
        private const string InvalidSessionMessage = "Invalid session";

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

            ValidateOptions(options);
            app.Use(async (context, next) => await AuthorizeAsync(context, next, options).ConfigureAwait(false));
            app.MapPost("/migration/plan/validate", async (HttpContext context) => await ValidatePlanAsync(context, options).ConfigureAwait(false));
            app.MapPost("/migration/jobs", async (HttpContext context) => await CreateJobAsync(context, engine, options).ConfigureAwait(false));
            app.MapPost("/migration/jobs/{runId}/apply", async (HttpContext context, string runId) => await ApplyJobAsync(context, engine, options, runId).ConfigureAwait(false));
            app.MapGet("/migration/jobs/{runId}/status", async (HttpContext context, string runId) => await GetStatusAsync(context, engine, runId).ConfigureAwait(false));
            app.MapPost("/migration/jobs/{runId}/cancel", async (HttpContext context, string runId) => await CancelJobAsync(context, engine, runId).ConfigureAwait(false));
        }

        private static async Task ApplyJobAsync(HttpContext context, MigrationEngine engine, MigrationHostOptions options, string runId)
        {
            await GuardAsync(
                context,
                "MigrationHost: apply failed.",
                "An error occurred during the apply operation.",
                StatusCodes.Status400BadRequest,
                runId,
                async () =>
                {
                    string body = await ReadBodyAsync(context).ConfigureAwait(false);
                    (AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode) = ParseApplyRequest(body);
                    if (!ArePathsAllowed(plan, options))
                    {
                        await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                        return;
                    }

                    MigrationJob? existing = engine.FindJob(runId);
                    if (existing == null)
                    {
                        await WriteJsonAsync(context, StatusCodes.Status404NotFound, new { error = "Unknown run id." }).ConfigureAwait(false);
                        return;
                    }

                    if (!MigrationEngine.IsPending(existing.Status))
                    {
                        await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "The run is not pending." }).ConfigureAwait(false);
                        return;
                    }

                    if (!string.Equals(existing.PlanDigest, plan.ComputeDigest(), StringComparison.Ordinal))
                    {
                        await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "The plan digest does not match the job." }).ConfigureAwait(false);
                        return;
                    }

                    MigrationJob job = engine.StartApply(runId, plan, approvedDigest, approvedTarget, approvedMode);
                    await WriteJsonAsync(context, StatusCodes.Status202Accepted, job).ConfigureAwait(false);
                }).ConfigureAwait(false);
        }

        private static bool ArePathsAllowed(AnointedAutomation.ETL.Recipes.MigrationPlan plan, MigrationHostOptions options)
        {
            if (!PathSecurity.IsAllowed(plan.SourcePath, options.AllowedPaths)
                || !PathSecurity.IsAllowed(plan.TargetPath, options.AllowedPaths))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(plan.RejectedRowsPath)
                && !PathSecurity.IsAllowed(plan.RejectedRowsPath, options.AllowedPaths))
            {
                return false;
            }

            return true;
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
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, InvalidOriginMessage).ConfigureAwait(false);
                return;
            }

            string host = context.Request.Host.Host;
            if (!options.AllowedHosts.Contains(host))
            {
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, InvalidHostMessage).ConfigureAwait(false);
                return;
            }

            if (!IsValidSession(context, options))
            {
                await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, InvalidSessionMessage).ConfigureAwait(false);
                return;
            }

            await next(context).ConfigureAwait(false);
        }

        private static async Task CancelJobAsync(HttpContext context, MigrationEngine engine, string runId)
        {
            await GuardAsync(
                context,
                "MigrationHost: cancel failed.",
                "An error occurred while cancelling the job.",
                StatusCodes.Status400BadRequest,
                runId,
                async () =>
                {
                    MigrationJob job = engine.Cancel(runId);
                    await WriteJsonAsync(context, StatusCodes.Status200OK, new { status = job.Status.ToString(), runId }).ConfigureAwait(false);
                }).ConfigureAwait(false);
        }

        private static async Task CreateJobAsync(HttpContext context, MigrationEngine engine, MigrationHostOptions options)
        {
            await GuardAsync(
                context,
                "MigrationHost: job creation failed.",
                "An error occurred while creating the job.",
                StatusCodes.Status400BadRequest,
                null,
                async () =>
                {
                    string body = await ReadBodyAsync(context).ConfigureAwait(false);
                    AnointedAutomation.ETL.Recipes.MigrationPlan plan = ParsePlan(body);
                    if (!ArePathsAllowed(plan, options))
                    {
                        await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                        return;
                    }

                    plan.Validate();
                    string runId = Guid.NewGuid().ToString("N");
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
                }).ConfigureAwait(false);
        }

        private static async Task GetStatusAsync(HttpContext context, MigrationEngine engine, string runId)
        {
            await GuardAsync(
                context,
                "MigrationHost: status failed.",
                "An error occurred while retrieving the job status.",
                StatusCodes.Status404NotFound,
                runId,
                async () =>
                {
                    MigrationJob job = engine.Status(runId);
                    await WriteJsonAsync(context, StatusCodes.Status200OK, job).ConfigureAwait(false);
                }).ConfigureAwait(false);
        }

        private static async Task GuardAsync(HttpContext context, string logMessage, string clientError, int errorStatus, string? runId, Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
            catch (FormatException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
            catch (IOException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException ex)
            {
                await LogAndFailAsync(context, logMessage, clientError, errorStatus, runId, ex).ConfigureAwait(false);
            }
        }

        private static bool IsLoopback(HttpContext context)
        {
            IPAddress? ip = context.Connection.RemoteIpAddress;
            if (ip == null)
            {
                return false;
            }

            return IPAddress.IsLoopback(ip);
        }

        private static bool IsLoopbackHost(string host)
        {
            string trimmed = host.Trim().Trim('[', ']');
            if (string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            IPAddress? parsed;
            return IPAddress.TryParse(trimmed, out parsed) && IPAddress.IsLoopback(parsed);
        }

        private static bool IsLoopbackOrigin(string origin)
        {
            Uri? uri;
            if (!Uri.TryCreate(origin, UriKind.Absolute, out uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                return false;
            }

            return IsLoopbackHost(uri.Host);
        }

        private static bool IsValidSession(HttpContext context, MigrationHostOptions options)
        {
            if (!options.SessionExpiresAt.HasValue || options.SessionExpiresAt.Value <= DateTimeOffset.UtcNow)
            {
                return false;
            }

            string secret = context.Request.Headers["X-Migration-Session"].ToString();
            byte[] secretBytes = Encoding.UTF8.GetBytes(secret);
            byte[] expectedBytes = Encoding.UTF8.GetBytes(options.SessionSecret);
            return expectedBytes.Length > 0
                && secretBytes.Length == expectedBytes.Length
                && CryptographicOperations.FixedTimeEquals(secretBytes, expectedBytes);
        }

        private static async Task LogAndFailAsync(HttpContext context, string logMessage, string clientError, int errorStatus, string? runId, Exception ex)
        {
            if (runId == null)
            {
                LogMessage.Error(logMessage, ex);
            }
            else
            {
                LogMessage.Error(logMessage, ex, ("runId", runId));
            }

            await WriteJsonAsync(context, errorStatus, new { error = clientError }).ConfigureAwait(false);
        }

        private static (AnointedAutomation.ETL.Recipes.MigrationPlan Plan, string ApprovedDigest, string ApprovedTarget, string ApprovedMode) ParseApplyRequest(string body)
        {
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidOperationException("The request body must be a JSON object.");
                }

                string approvedDigest = ReadRequiredString(document.RootElement, "approvedDigest");
                string approvedTarget = ReadRequiredString(document.RootElement, "approvedTarget");
                string approvedMode = ReadRequiredString(document.RootElement, "approvedMode");
                JsonElement planElement;
                if (!document.RootElement.TryGetProperty("plan", out planElement))
                {
                    throw new InvalidOperationException("plan is required.");
                }

                AnointedAutomation.ETL.Recipes.MigrationPlan plan = ParsePlan(planElement.GetRawText());
                return (plan, approvedDigest, approvedTarget, approvedMode);
            }
        }

        private static AnointedAutomation.ETL.Recipes.MigrationPlan ParsePlan(string body)
        {
            AnointedAutomation.ETL.Recipes.MigrationPlan? planValue = JsonSerializer.Deserialize<AnointedAutomation.ETL.Recipes.MigrationPlan>(body);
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
            JsonElement property;
            if (!element.TryGetProperty(name, out property) || property.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException(name + " is required.");
            }

            string? value = property.GetString();
            if (value == null)
            {
                throw new InvalidOperationException(name + " is required.");
            }

            return value;
        }

        private static void ValidateHosts(MigrationHostOptions options)
        {
            if (options.AllowedHosts.Count == 0)
            {
                throw new ArgumentException("At least one allowed host is required.", nameof(options));
            }

            for (int i = 0; i < options.AllowedHosts.Count; i++)
            {
                if (!IsLoopbackHost(options.AllowedHosts[i]))
                {
                    throw new ArgumentException("Allowed hosts must be loopback hosts.", nameof(options));
                }
            }
        }

        private static void ValidateOptions(MigrationHostOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.SessionSecret))
            {
                throw new ArgumentException("A session secret is required.", nameof(options));
            }

            if (!options.SessionExpiresAt.HasValue)
            {
                throw new ArgumentException("A session secret expiry is required.", nameof(options));
            }

            ValidateHosts(options);
            ValidateOrigins(options);
            if (options.AllowedPaths.Count == 0)
            {
                throw new ArgumentException("At least one allowed path is required.", nameof(options));
            }

            if (options.MaxConcurrentJobs <= 0)
            {
                throw new ArgumentException("The concurrent job limit must be greater than zero.", nameof(options));
            }
        }

        private static void ValidateOrigins(MigrationHostOptions options)
        {
            if (options.AllowedOrigins.Count == 0)
            {
                throw new ArgumentException("At least one allowed origin is required.", nameof(options));
            }

            for (int i = 0; i < options.AllowedOrigins.Count; i++)
            {
                if (!IsLoopbackOrigin(options.AllowedOrigins[i]))
                {
                    throw new ArgumentException("Allowed origins must be loopback origins.", nameof(options));
                }
            }
        }

        private static async Task ValidatePlanAsync(HttpContext context, MigrationHostOptions options)
        {
            await GuardAsync(
                context,
                "MigrationHost: plan/validate failed.",
                "An error occurred while processing the plan.",
                StatusCodes.Status400BadRequest,
                null,
                async () =>
                {
                    string body = await ReadBodyAsync(context).ConfigureAwait(false);
                    AnointedAutomation.ETL.Recipes.MigrationPlan plan = ParsePlan(body);
                    if (!ArePathsAllowed(plan, options))
                    {
                        await WriteJsonAsync(context, StatusCodes.Status400BadRequest, new { error = "Invalid path" }).ConfigureAwait(false);
                        return;
                    }

                    string digest = MigrationEngine.Plan(plan);
                    await WriteJsonAsync(context, StatusCodes.Status200OK, new { digest }).ConfigureAwait(false);
                }).ConfigureAwait(false);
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
