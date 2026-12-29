// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Cli;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AnointedAutomation.ETL.Cli.Tests
{
    public class MigrationHostTests
    {
        [Fact]
        public async Task CliAndHost_ProduceSamePlanDigestAndResult()
        {
            // Assumption: the CLI and the GUI host derive the same digest for one plan and write the same target bytes.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 5);
                string planFile = Path.Combine(dir, "plan.json");
                plan.Save(planFile);
                string digest = plan.ComputeDigest();

                StringWriter cliValidateOut = new StringWriter();
                int cliValidateExit = await MigrationCli.Run(new[] { "validate", "--plan", planFile }, new StringReader(string.Empty), cliValidateOut, new StringWriter(), CancellationToken.None);
                Assert.Equal(MigrationCli.ExitSuccess, cliValidateExit);
                using JsonDocument cliDocument = JsonDocument.Parse(cliValidateOut.ToString());
                string cliDigest = cliDocument.RootElement.GetProperty("digest").GetString() ?? throw new InvalidOperationException("Missing CLI digest.");
                Assert.Equal(digest, cliDigest);

                string cliStore = Path.Combine(dir, "cli-jobs");
                StringWriter cliApplyOut = new StringWriter();
                int cliApplyExit = await MigrationCli.Run(new[] { "apply", "--plan", planFile, "--approve", digest, "--run-id", "cli-run", "--store", cliStore }, new StringReader(string.Empty), cliApplyOut, new StringWriter(), CancellationToken.None);
                Assert.Equal(MigrationCli.ExitSuccess, cliApplyExit);
                MigrationJob? cliJob = JsonSerializer.Deserialize<MigrationJob>(cliApplyOut.ToString());
                if (cliJob == null)
                {
                    throw new InvalidOperationException("CLI returned no job.");
                }

                string cliTarget = await File.ReadAllTextAsync(plan.TargetPath);
                File.Delete(plan.TargetPath);

                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "host-jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                using StringContent validateContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage validateResponse = await client.PostAsync("/migration/plan/validate", validateContent);
                Assert.Equal(HttpStatusCode.OK, validateResponse.StatusCode);
                string validateBody = await validateResponse.Content.ReadAsStringAsync();
                using JsonDocument hostDocument = JsonDocument.Parse(validateBody);
                string hostDigest = hostDocument.RootElement.GetProperty("digest").GetString() ?? throw new InvalidOperationException("Missing host digest.");
                Assert.Equal(digest, hostDigest);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
                using JsonDocument createDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
                string hostRunId = createDocument.RootElement.GetProperty("runId").GetString() ?? throw new InvalidOperationException("Missing host runId.");

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = digest, approvedTarget = plan.TargetPath, approvedMode = plan.Mode, plan });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/" + hostRunId + "/apply", applyContent);
                Assert.Equal(HttpStatusCode.Accepted, applyResponse.StatusCode);
                MigrationJob hostJob = await WaitForTerminalAsync(client, hostRunId);
                Assert.Equal(MigrationJobStatus.Completed, hostJob.Status);
                Assert.Equal(cliJob.Counts.Written, hostJob.Counts.Written);
                Assert.Equal(cliTarget, await File.ReadAllTextAsync(plan.TargetPath));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Apply_MissingFields_Returns400()
        {
            // Assumption: a body missing the plan or approved fields is a logged bad request, not a server error.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = "x" });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/some-run/apply", applyContent);
                Assert.Equal(HttpStatusCode.BadRequest, applyResponse.StatusCode);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Apply_RejectsAlteredPlan()
        {
            // Assumption: a plan that differs from the plan stored for the pending job is rejected.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                AnointedAutomation.ETL.Recipes.MigrationPlan altered = CreatePlan(allowed, 2);
                altered.PreviewCount = 1;
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationEngine engine = new MigrationEngine(store);
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                using JsonDocument createDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
                string runId = createDocument.RootElement.GetProperty("runId").GetString() ?? throw new InvalidOperationException("Missing runId.");

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = altered.ComputeDigest(), approvedTarget = altered.TargetPath, approvedMode = altered.Mode, plan = altered });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/" + runId + "/apply", applyContent);
                Assert.Equal(HttpStatusCode.BadRequest, applyResponse.StatusCode);
                Assert.False(File.Exists(plan.TargetPath));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Apply_RejectsNonPendingRunId()
        {
            // Assumption: a completed run id cannot be applied again through the host.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationEngine engine = new MigrationEngine(store);
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                using JsonDocument createDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
                string runId = createDocument.RootElement.GetProperty("runId").GetString() ?? throw new InvalidOperationException("Missing runId.");

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = plan.ComputeDigest(), approvedTarget = plan.TargetPath, approvedMode = plan.Mode, plan });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/" + runId + "/apply", applyContent);
                Assert.Equal(HttpStatusCode.Accepted, applyResponse.StatusCode);
                await WaitForTerminalAsync(client, runId);

                using StringContent secondContent = JsonContent(applyJson);
                using HttpResponseMessage secondResponse = await client.PostAsync("/migration/jobs/" + runId + "/apply", secondContent);
                Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Apply_RejectsUnknownDigest()
        {
            // Assumption: an apply whose approved digest does not match the plan is rejected and writes nothing.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationEngine engine = new MigrationEngine(store);
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
                using JsonDocument createDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
                string runId = createDocument.RootElement.GetProperty("runId").GetString() ?? throw new InvalidOperationException("Missing runId.");

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = "unknown-digest", approvedTarget = plan.TargetPath, approvedMode = plan.Mode, plan });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/" + runId + "/apply", applyContent);
                Assert.Equal(HttpStatusCode.BadRequest, applyResponse.StatusCode);
                Assert.False(File.Exists(plan.TargetPath));
                Assert.Single(store.List());
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Apply_RejectsUnknownRunId()
        {
            // Assumption: apply requires an existing pending job for the run id.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationEngine engine = new MigrationEngine(store);
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = plan.ComputeDigest(), approvedTarget = plan.TargetPath, approvedMode = plan.Mode, plan });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/missing-run/apply", applyContent);
                Assert.Equal(HttpStatusCode.NotFound, applyResponse.StatusCode);
                Assert.Empty(store.List());
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_EndToEnd_CreateApplyAndStatus()
        {
            // Assumption: the host contract creates a job, starts a background apply, and reports its completed status.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 4);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
                string createBody = await createResponse.Content.ReadAsStringAsync();
                using JsonDocument createDocument = JsonDocument.Parse(createBody);
                string runId = createDocument.RootElement.GetProperty("runId").GetString() ?? throw new InvalidOperationException("Missing runId.");
                string digest = createDocument.RootElement.GetProperty("digest").GetString() ?? throw new InvalidOperationException("Missing digest.");
                Assert.Equal(plan.ComputeDigest(), digest);

                string applyJson = JsonSerializer.Serialize(new { approvedDigest = digest, approvedTarget = plan.TargetPath, approvedMode = plan.Mode, plan });
                using StringContent applyContent = JsonContent(applyJson);
                using HttpResponseMessage applyResponse = await client.PostAsync("/migration/jobs/" + runId + "/apply", applyContent);
                Assert.Equal(HttpStatusCode.Accepted, applyResponse.StatusCode);

                MigrationJob job = await WaitForTerminalAsync(client, runId);
                Assert.Equal(MigrationJobStatus.Completed, job.Status);
                Assert.Equal(4, job.Counts.Written);
                Assert.Equal(4, (await File.ReadAllLinesAsync(plan.TargetPath)).Length);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_Logs_DoNotContainBodyRecordValues()
        {
            // Assumption: logging a failed plan validation records a length, never the body's record values.
            string dir = TestFiles.TempDir();
            try
            {
                string sentinel = "SENSITIVE-RECORD-VALUE-1914";
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                plan.BatchSize = 0;
                string planJson = JsonSerializer.Serialize(plan);
                planJson = planJson.Insert(planJson.Length - 1, ",\"RecordValue\":\"" + sentinel + "\"");
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                List<LogMessage> entries = new List<LogMessage>();
                LogMessage.LogAddedEventHandler handler = (sender, args) =>
                {
                    lock (entries)
                    {
                        entries.Add(args.Log);
                    }
                };
                LogMessage.LogAdded += handler;
                try
                {
                    using StringContent content = JsonContent(planJson);
                    using HttpResponseMessage response = await client.PostAsync("/migration/plan/validate", content);
                    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
                }
                finally
                {
                    LogMessage.LogAdded -= handler;
                }

                bool sawLog = false;
                bool sawSentinel = false;
                lock (entries)
                {
                    foreach (LogMessage entry in entries)
                    {
                        if (entry.Message != null && entry.Message.Contains("plan/validate failed.", StringComparison.Ordinal))
                        {
                            sawLog = true;
                        }

                        if (entry.Message != null && entry.Message.Contains(sentinel, StringComparison.Ordinal))
                        {
                            sawSentinel = true;
                        }
                    }
                }

                Assert.True(sawLog);
                Assert.False(sawSentinel);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RefusesOptionsWithoutAllowedHostsOrPaths()
        {
            // Assumption: the host refuses to map when allowed hosts, origins or paths are missing or not loopback.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));

                MigrationHostOptions noHosts = HostOptions(allowed);
                noHosts.AllowedHosts = new List<string>();
                Assert.Throws<ArgumentException>(() => MapWithTestServer(engine, noHosts));

                MigrationHostOptions remoteHost = HostOptions(allowed);
                remoteHost.AllowedHosts = new List<string> { "evil.example" };
                Assert.Throws<ArgumentException>(() => MapWithTestServer(engine, remoteHost));

                MigrationHostOptions noPaths = HostOptions(allowed);
                noPaths.AllowedPaths = new List<string>();
                Assert.Throws<ArgumentException>(() => MapWithTestServer(engine, noPaths));

                MigrationHostOptions remoteOrigin = HostOptions(allowed);
                remoteOrigin.AllowedOrigins = new List<string> { "http://evil.example" };
                Assert.Throws<ArgumentException>(() => MapWithTestServer(engine, remoteOrigin));

                await Task.CompletedTask;
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsExpiredSession()
        {
            // Assumption: an expired session secret is unauthorized.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                options.SessionExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                using StringContent content = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage response = await client.PostAsync("/migration/plan/validate", content);
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                Assert.Contains("Invalid session", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsInvalidHost()
        {
            // Assumption: a Host header outside the allowed list is forbidden.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/migration/plan/validate");
                request.Headers.Host = "evil.example";
                request.Content = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage response = await client.SendAsync(request);
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
                Assert.Contains("Invalid host", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsInvalidOrigin()
        {
            // Assumption: an origin outside the allowed list is forbidden before any handler runs.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/migration/plan/validate");
                request.Headers.Add("Origin", "http://evil.example");
                request.Content = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage response = await client.SendAsync(request);
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
                Assert.Contains("Invalid origin", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsInvalidSession()
        {
            // Assumption: a wrong session secret is unauthorized.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, "wrong-secret");
                using StringContent content = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage response = await client.PostAsync("/migration/plan/validate", content);
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                Assert.Contains("Invalid session", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsMissingCredentials()
        {
            // Assumption: a request without the session credentials header is unauthorized.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = app.GetTestClient();
                using StringContent content = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage response = await client.PostAsync("/migration/plan/validate", content);
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                Assert.Contains("Invalid session", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_RejectsPathOutsideAllowedRoots()
        {
            // Assumption: a plan whose target lies outside the allowed roots is rejected without saving a job.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(allowed, 2);
                plan.TargetPath = Path.Combine(dir, "outside.jsonl");
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationEngine engine = new MigrationEngine(store);
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);

                using StringContent validateContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage validateResponse = await client.PostAsync("/migration/plan/validate", validateContent);
                string validateBody = await validateResponse.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.BadRequest, validateResponse.StatusCode);
                Assert.Contains("Invalid path", validateBody, StringComparison.Ordinal);

                using StringContent createContent = JsonContent(JsonSerializer.Serialize(plan));
                using HttpResponseMessage createResponse = await client.PostAsync("/migration/jobs", createContent);
                string createBody = await createResponse.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);
                Assert.Contains("Invalid path", createBody, StringComparison.Ordinal);
                Assert.Empty(store.List());
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Host_UnknownRunId_Returns404()
        {
            // Assumption: an unknown run id on status is reported as not found.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                Directory.CreateDirectory(allowed);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationHostOptions options = HostOptions(allowed);
                await using WebApplication app = await StartAsync(engine, options);
                using HttpClient client = CreateClient(app, options.SessionSecret);
                using HttpResponseMessage response = await client.GetAsync("/migration/jobs/missing/status");
                string body = await response.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.Contains("An error occurred while retrieving the job status.", body, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        private static HttpClient CreateClient(WebApplication app, string secret)
        {
            HttpClient client = app.GetTestClient();
            client.DefaultRequestHeaders.Add("X-Migration-Session", secret);
            return client;
        }

        private static AnointedAutomation.ETL.Recipes.MigrationPlan CreatePlan(string dir, int count)
        {
            string source = Path.Combine(dir, "source.jsonl");
            using (StreamWriter writer = new StreamWriter(source))
            {
                for (int i = 0; i < count; i++)
                {
                    writer.WriteLine("{\"id\":\"" + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\",\"value\":\"v" + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\"}");
                }
            }

            return new AnointedAutomation.ETL.Recipes.MigrationPlan
            {
                SourcePath = source,
                SourceFormat = "jsonl",
                TargetPath = Path.Combine(dir, "target.jsonl"),
                TargetFormat = "jsonl",
                Mode = "insert",
                BatchSize = 2,
                PreviewCount = 2,
                TargetKey = "id",
            };
        }

        private static MigrationHostOptions HostOptions(string allowedRoot)
        {
            return new MigrationHostOptions
            {
                SessionSecret = "test-session-secret",
                SessionExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
                AllowedHosts = new List<string> { "localhost" },
                AllowedOrigins = new List<string> { "http://localhost" },
                AllowedPaths = new List<string> { allowedRoot },
            };
        }

        private static StringContent JsonContent(string json)
        {
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private static void MapWithTestServer(MigrationEngine engine, MigrationHostOptions options)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            WebApplication app = builder.Build();
            try
            {
                MigrationHost.Map(app, engine, options);
            }
            finally
            {
                app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }

        private static async Task<WebApplication> StartAsync(MigrationEngine engine, MigrationHostOptions options)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            WebApplication app = builder.Build();
            app.Use(async (context, next) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                await next(context).ConfigureAwait(false);
            });
            MigrationHost.Map(app, engine, options);
            await app.StartAsync().ConfigureAwait(false);
            return app;
        }

        private static async Task<MigrationJob> WaitForTerminalAsync(HttpClient client, string runId)
        {
            for (int i = 0; i < 500; i++)
            {
                using HttpResponseMessage response = await client.GetAsync("/migration/jobs/" + runId + "/status");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                string body = await response.Content.ReadAsStringAsync();
                MigrationJob? job = JsonSerializer.Deserialize<MigrationJob>(body);
                if (job == null)
                {
                    throw new InvalidOperationException("Status response was empty.");
                }

                if (job.Status == MigrationJobStatus.Completed || job.Status == MigrationJobStatus.Failed || job.Status == MigrationJobStatus.Cancelled)
                {
                    return job;
                }

                await Task.Delay(10);
            }

            throw new InvalidOperationException("Timed out waiting for run " + runId + ".");
        }
    }
}
