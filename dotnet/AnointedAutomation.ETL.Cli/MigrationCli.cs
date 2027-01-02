// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.Scheduling;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>The CLI entry logic, testable with injected writers.</summary>
    public static partial class MigrationCli
    {
        private const string ApproveOption = "--approve";

        private const string CommandFailedMessage = "MigrationCli: command failed.";

        /// <summary>Failure exit code.</summary>
        public const int ExitFailure = 1;

        /// <summary>Success exit code.</summary>
        public const int ExitSuccess = 0;

        /// <summary>Usage error exit code.</summary>
        public const int ExitUsage = 2;

        private const string PlanOption = "--plan";

        private const string PlanRequiredMessage = "--plan is required.";

        private const string RunIdOption = "--run-id";

        private const string RunIdRequiredMessage = "--run-id is required.";

        /// <summary>Runs a CLI command.</summary>
        /// <param name="args">The arguments.</param>
        /// <param name="stdin">The input.</param>
        /// <param name="stdout">The output.</param>
        /// <param name="stderr">The error output.</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>The exit code.</returns>
        public static async Task<int> Run(string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr, CancellationToken ct)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (stdin == null)
            {
                throw new ArgumentNullException(nameof(stdin));
            }

            if (stdout == null)
            {
                throw new ArgumentNullException(nameof(stdout));
            }

            if (stderr == null)
            {
                throw new ArgumentNullException(nameof(stderr));
            }

            if (args.Length == 0)
            {
                await WriteUsageAsync(stderr).ConfigureAwait(false);
                return ExitUsage;
            }

            string command = args[0];
            if (string.Equals(command, "help", StringComparison.Ordinal)
                || string.Equals(command, "--help", StringComparison.Ordinal)
                || string.Equals(command, "-h", StringComparison.Ordinal))
            {
                await WriteUsageAsync(stdout).ConfigureAwait(false);
                return ExitSuccess;
            }

            try
            {
                return await RunCommandAsync(command, args, stdin, stdout, stderr, ct).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (FormatException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (IOException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Error(CommandFailedMessage, ex);
                return await FailAsync(stderr, ex).ConfigureAwait(false);
            }
        }

        private static void AddCommaList(string? value, System.Collections.Generic.List<string> target)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            foreach (string part in value.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                target.Add(part.Trim());
            }
        }

        private static async Task<int> ApplyAsync(string[] args, TextWriter stdout, CancellationToken ct)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            if (GetOption(args, ApproveOption, out string? approved) < 0 || string.IsNullOrWhiteSpace(approved))
            {
                throw new ArgumentException("--approve <digest> is required.");
            }

            MigrationPlan plan = LoadPlan(planPath);
            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            GetOption(args, RunIdOption, out string? runId);
            MigrationJob job;
            if (!string.IsNullOrWhiteSpace(runId))
            {
                job = await engine.ApplyWithRunIdAsync(runId, plan, approved, plan.TargetPath, plan.Mode, ct).ConfigureAwait(false);
            }
            else
            {
                job = await engine.ApplyAsync(plan, approved, plan.TargetPath, plan.Mode, ct).ConfigureAwait(false);
            }

            await stdout.WriteLineAsync(JsonSerializer.Serialize(job)).ConfigureAwait(false);
            return ExitSuccess;
        }

        private static async Task<MigrationHostOptions> BuildHostOptionsAsync(string[] args, TextReader stdin, CancellationToken ct)
        {
            string secret = await ReadSessionSecretAsync(args, stdin, ct).ConfigureAwait(false);
            MigrationHostOptions options = new MigrationHostOptions
            {
                SessionSecret = secret,
                SessionExpiresAt = DateTimeOffset.UtcNow.AddMinutes(ReadExpiryMinutes(args)),
            };
            AddCommaList(GetOptionValue(args, "--allowed-origins"), options.AllowedOrigins);
            AddCommaList(GetOptionValue(args, "--allowed-hosts"), options.AllowedHosts);
            AddCommaList(GetOptionValue(args, "--allowed-paths"), options.AllowedPaths);
            return options;
        }

        private static int Cancel(string[] args, TextWriter stdout)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            MigrationJob job = engine.Cancel(runId);
            stdout.WriteLine(JsonSerializer.Serialize(new { status = job.Status.ToString(), runId }));
            return ExitSuccess;
        }

        private static IJobStore CreateStore(string? storePath)
        {
            string path = string.IsNullOrWhiteSpace(storePath) ? DefaultStore() : storePath;
            return new FileJobStore(path);
        }

        private static string DefaultStore()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".anointed-etl", "jobs");
        }

        private static int Discover(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            plan.Validate();
            System.Collections.Generic.List<JsonObject> source = MigrationEngine.ReadSource(plan);
            stdout.WriteLine(JsonSerializer.Serialize(new { count = source.Count, digest = plan.ComputeDigest() }));
            return ExitSuccess;
        }

        private static int DryRun(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            MigrationCounts counts = MigrationEngine.DryRun(plan);
            stdout.WriteLine(JsonSerializer.Serialize(counts));
            return ExitSuccess;
        }

        private static int Export(string[] args, TextWriter stdout)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            GetOption(args, "--output", out string? output);
            if (string.IsNullOrWhiteSpace(output))
            {
                output = runId + ".json";
            }

            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            string summary = engine.Export(runId, output);
            stdout.WriteLine(JsonSerializer.Serialize(new { exported = output, summary }));
            return ExitSuccess;
        }

        private static async Task<int> FailAsync(TextWriter stderr, Exception ex)
        {
            await stderr.WriteLineAsync("error: " + ex.Message).ConfigureAwait(false);
            return ExitFailure;
        }

        private static int GetOption(string[] args, string name, out string? value)
        {
            value = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.Ordinal))
                {
                    value = args[i + 1];
                    return i;
                }
            }

            return -1;
        }

        private static string? GetOptionValue(string[] args, string name)
        {
            GetOption(args, name, out string? value);
            return value;
        }

        private static string? GetStorePath(string[] args)
        {
            if (GetOption(args, "--store", out string? store) >= 0)
            {
                return store;
            }

            return null;
        }

        private static MigrationPlan LoadPlan(string path)
        {
            return MigrationPlan.Load(path);
        }

        private static int Preview(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            System.Collections.Generic.List<JsonObject> preview = MigrationEngine.Preview(plan);
            stdout.WriteLine(JsonSerializer.Serialize(preview));
            return ExitSuccess;
        }

        private static int ReadExpiryMinutes(string[] args)
        {
            if (GetOption(args, "--session-expiry-minutes", out string? minutesText) < 0 || string.IsNullOrWhiteSpace(minutesText))
            {
                throw new ArgumentException("--session-expiry-minutes <minutes> is required.");
            }

            if (!int.TryParse(minutesText, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) || minutes <= 0)
            {
                throw new ArgumentException("--session-expiry-minutes must be a positive integer.");
            }

            return minutes;
        }

        private static string ReadOwnerOnlySecret(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The session secret file does not exist.", path);
            }

            if (!OperatingSystem.IsWindows())
            {
                UnixFileMode mode = File.GetUnixFileMode(path);
                UnixFileMode groupOrOther = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
                    | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
                if ((mode & groupOrOther) != 0)
                {
                    throw new InvalidOperationException("The session secret file must be readable only by its owner.");
                }
            }

            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    return lines[i].Trim();
                }
            }

            throw new InvalidOperationException("The session secret file is empty.");
        }

        private static async Task<string> ReadSessionSecretAsync(string[] args, TextReader stdin, CancellationToken ct)
        {
            if (GetOption(args, "--session-secret-file", out string? secretFile) >= 0)
            {
                if (string.IsNullOrWhiteSpace(secretFile))
                {
                    throw new ArgumentException("--session-secret-file <path> is required.");
                }

                return ReadOwnerOnlySecret(secretFile);
            }

            string? line = await stdin.ReadLineAsync(ct).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(line))
            {
                throw new ArgumentException("Provide the session secret on --session-secret-file <path> or on standard input.");
            }

            return line.Trim();
        }

        private static int Reconcile(string[] args, TextWriter stdout)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            MigrationJob job = engine.Reconcile(runId, plan);
            stdout.WriteLine(JsonSerializer.Serialize(job));
            return ExitSuccess;
        }

        private static async Task<int> ResumeAsync(string[] args, TextWriter stdout, CancellationToken ct)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            GetOption(args, ApproveOption, out string? approved);
            if (string.IsNullOrWhiteSpace(approved))
            {
                throw new ArgumentException("--approve <digest> is required.");
            }

            MigrationPlan plan = LoadPlan(planPath);
            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            MigrationJob job = await engine.ResumeAsync(runId, plan, approved, ct).ConfigureAwait(false);
            await stdout.WriteLineAsync(JsonSerializer.Serialize(job)).ConfigureAwait(false);
            return ExitSuccess;
        }

        private static async Task<int> RunCommandAsync(string command, string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr, CancellationToken ct)
        {
            if (string.Equals(command, "apply", StringComparison.Ordinal))
            {
                return await ApplyAsync(args, stdout, ct).ConfigureAwait(false);
            }

            if (string.Equals(command, "resume", StringComparison.Ordinal))
            {
                return await ResumeAsync(args, stdout, ct).ConfigureAwait(false);
            }

            if (string.Equals(command, "serve", StringComparison.Ordinal))
            {
                return await ServeAsync(args, stdin, stdout, ct).ConfigureAwait(false);
            }

            if (string.Equals(command, "schedule", StringComparison.Ordinal))
            {
                return Schedule(args, stdout);
            }

            if (string.Equals(command, "pause", StringComparison.Ordinal))
            {
                return Pause(args, stdout);
            }

            if (string.Equals(command, "revoke", StringComparison.Ordinal))
            {
                return Revoke(args, stdout);
            }

            int? sync = RunSyncCommand(command, args, stdout);
            if (sync.HasValue)
            {
                return sync.Value;
            }

            await stderr.WriteLineAsync("Unknown command: " + command).ConfigureAwait(false);
            await WriteUsageAsync(stderr).ConfigureAwait(false);
            return ExitUsage;
        }

        private static int? RunSyncCommand(string command, string[] args, TextWriter stdout)
        {
            if (string.Equals(command, "cancel", StringComparison.Ordinal))
            {
                return Cancel(args, stdout);
            }

            if (string.Equals(command, "discover", StringComparison.Ordinal))
            {
                return Discover(args, stdout);
            }

            if (string.Equals(command, "dry-run", StringComparison.Ordinal))
            {
                return DryRun(args, stdout);
            }

            if (string.Equals(command, "export", StringComparison.Ordinal))
            {
                return Export(args, stdout);
            }

            if (string.Equals(command, "preview", StringComparison.Ordinal))
            {
                return Preview(args, stdout);
            }

            if (string.Equals(command, "reconcile", StringComparison.Ordinal))
            {
                return Reconcile(args, stdout);
            }

            if (string.Equals(command, "status", StringComparison.Ordinal))
            {
                return Status(args, stdout);
            }

            if (string.Equals(command, "validate", StringComparison.Ordinal))
            {
                return Validate(args, stdout);
            }

            if (string.Equals(command, "verify", StringComparison.Ordinal))
            {
                return Verify(args, stdout);
            }

            return null;
        }

        private static async Task<int> ServeAsync(string[] args, TextReader stdin, TextWriter stdout, CancellationToken ct)
        {
            if (GetOption(args, "--urls", out string? urls) < 0 || string.IsNullOrWhiteSpace(urls))
            {
                throw new ArgumentException("--urls is required.");
            }

            MigrationHostOptions options = await BuildHostOptionsAsync(args, stdin, ct).ConfigureAwait(false);
            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store, options.MaxConcurrentJobs);
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            WebApplication app = builder.Build();
            app.Urls.Add(urls);
            MigrationHost.Map(app, engine, options);
            using CancellationTokenRegistration registration = app.Lifetime.ApplicationStopping.Register(engine.RequestStop);
            await stdout.WriteLineAsync("Serving on " + urls).ConfigureAwait(false);
            await app.StartAsync(ct).ConfigureAwait(false);
            try
            {
                await app.WaitForShutdownAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("MigrationCli: serve cancelled.", ex);
            }
            finally
            {
                await engine.ShutdownAsync().ConfigureAwait(false);
            }

            return ExitSuccess;
        }

        private static int Status(string[] args, TextWriter stdout)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            MigrationJob job = engine.Status(runId);
            stdout.WriteLine(JsonSerializer.Serialize(job));
            return ExitSuccess;
        }

        private static int Validate(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            string digest = MigrationEngine.Plan(plan);
            stdout.WriteLine(JsonSerializer.Serialize(new { valid = true, digest }));
            return ExitSuccess;
        }

        private static int Verify(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            bool ok = MigrationEngine.Verify(plan);
            stdout.WriteLine(ok ? "verified" : "verification failed");
            return ok ? ExitSuccess : ExitFailure;
        }

        private static async Task WriteUsageAsync(TextWriter writer)
        {
            await writer.WriteLineAsync("Usage: anointed-etl <command> [options]").ConfigureAwait(false);
            await writer.WriteLineAsync("  discover --plan <path>").ConfigureAwait(false);
            await writer.WriteLineAsync("  validate --plan <path>").ConfigureAwait(false);
            await writer.WriteLineAsync("  preview --plan <path>").ConfigureAwait(false);
            await writer.WriteLineAsync("  dry-run --plan <path>").ConfigureAwait(false);
            await writer.WriteLineAsync("  apply --plan <path> --approve <digest> [--run-id <id>] [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  schedule --plan <path> [--schedule-id <id>] [--time-zone <id>] [--frequency Daily|Weekly|Monthly] [--interval <n>] [--anchor <datetime>] [--max-records <n>] [--max-bytes <n>] [--run-quota <n>] [--timeout-seconds <n>] [--retention-days <n>] [--approve <digest>] [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  status --run-id <id> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  pause --run-id <id> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  revoke --schedule-id <id> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  cancel --run-id <id> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  resume --run-id <id> --plan <path> --approve <digest> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  reconcile --run-id <id> --plan <path> [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  verify --plan <path>").ConfigureAwait(false);
            await writer.WriteLineAsync("  export --run-id <id> [--output <path>] [--store <dir>]").ConfigureAwait(false);
            await writer.WriteLineAsync("  serve --urls <url> --allowed-origins <list> --allowed-hosts <list> --allowed-paths <list> --session-expiry-minutes <minutes> [--session-secret-file <path>] [--store <dir>]").ConfigureAwait(false);
        }
    }
}
