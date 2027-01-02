// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Cli;
using Xunit;

namespace AnointedAutomation.ETL.Cli.Tests
{
    public class MigrationEngineTests
    {
        [Fact]
        public async Task Apply_ExportsRejectedRows()
        {
            // Assumption: rows without a usable key are exported when RejectedRowsPath is set.
            string dir = TestFiles.TempDir();
            try
            {
                string[] lines =
                {
                    "{\"id\":\"1\",\"value\":\"a\"}",
                    "{\"value\":\"no-key\"}",
                };
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlanFromLines(dir, lines);
                plan.RejectedRowsPath = Path.Combine(dir, "rejected.jsonl");
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationJob job = await engine.ApplyAsync(plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, default);
                Assert.Equal(MigrationJobStatus.Completed, job.Status);
                Assert.Equal(1, job.Counts.Written);
                Assert.Equal(1, job.Counts.Failed);
                Assert.True(File.Exists(plan.RejectedRowsPath));
                string[] rejected = await File.ReadAllLinesAsync(plan.RejectedRowsPath);
                Assert.Single(rejected);
                Assert.Contains("no-key", rejected[0], StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Apply_KeepsUnkeyedTargetRows()
        {
            // Assumption: apply preserves existing target lines without a usable key.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 2);
                await File.WriteAllTextAsync(plan.TargetPath, "{\"legacy\":\"row without key\"}\n");
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationJob job = await engine.ApplyAsync(plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, default);
                Assert.Equal(MigrationJobStatus.Completed, job.Status);
                string[] lines = await File.ReadAllLinesAsync(plan.TargetPath);
                Assert.Equal(3, lines.Length);
                Assert.Contains("legacy", lines[0], StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Apply_RejectsAlteredDigest()
        {
            // Assumption: an altered plan digest is rejected before any write.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                Assert.Throws<InvalidOperationException>(() => engine.ApplyAsync(plan, "bad", plan.TargetPath, plan.Mode, default).GetAwaiter().GetResult());
                Assert.False(File.Exists(plan.TargetPath));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Apply_WritesExactCount()
        {
            // Assumption: approved apply writes every source row exactly once.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 5);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                string digest = plan.ComputeDigest();
                MigrationJob job = await engine.ApplyAsync(plan, digest, plan.TargetPath, plan.Mode, default);
                Assert.Equal(MigrationJobStatus.Completed, job.Status);
                Assert.Equal(5, job.Counts.Written);
                string[] lines = await File.ReadAllLinesAsync(plan.TargetPath);
                Assert.Equal(5, lines.Length);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Cancel_CompletedJob_ReturnsCompletedStatus()
        {
            // Assumption: cancelling a finished job returns its real status instead of Cancelled.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                string runId = "completed-run";
                await engine.ApplyWithRunIdAsync(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, CancellationToken.None);
                MigrationJob cancelled = engine.Cancel(runId);
                Assert.Equal(MigrationJobStatus.Completed, cancelled.Status);

                string storePath = Path.Combine(dir, "jobs");
                StringWriter output = new StringWriter();
                int exit = await MigrationCli.Run(new[] { "cancel", "--run-id", runId, "--store", storePath }, new StringReader(string.Empty), output, new StringWriter(), CancellationToken.None);
                Assert.Equal(MigrationCli.ExitSuccess, exit);
                Assert.Contains("Completed", output.ToString(), StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Cancel_QueuedJob_EndsCancelled()
        {
            // Assumption: cancelling a queued job ends it as Cancelled while another job holds the slot.
            string dir = TestFiles.TempDir();
            try
            {
                string dirBlocker = Path.Combine(dir, "blocker");
                string dirQueued = Path.Combine(dir, "queued");
                Directory.CreateDirectory(dirBlocker);
                Directory.CreateDirectory(dirQueued);
                AnointedAutomation.ETL.Recipes.MigrationPlan blockerPlan = CreatePlan(dirBlocker, 4);
                AnointedAutomation.ETL.Recipes.MigrationPlan queuedPlan = CreatePlan(dirQueued, 3);
                using ManualResetEventSlim started = new ManualResetEventSlim(false);
                using ManualResetEventSlim release = new ManualResetEventSlim(false);
                BlockingStore store = new BlockingStore(new FileJobStore(Path.Combine(dir, "jobs")), "blocker-run", started, release);
                MigrationEngine engine = new MigrationEngine(store, 1);

                engine.StartApply("blocker-run", blockerPlan, blockerPlan.ComputeDigest(), blockerPlan.TargetPath, blockerPlan.Mode);
                Assert.True(started.Wait(TimeSpan.FromSeconds(10)));
                engine.StartApply("queued-run", queuedPlan, queuedPlan.ComputeDigest(), queuedPlan.TargetPath, queuedPlan.Mode);
                engine.Cancel("queued-run");
                MigrationJob cancelled = await WaitForTerminalAsync(engine, "queued-run");
                Assert.Equal(MigrationJobStatus.Cancelled, cancelled.Status);
                release.Set();
                MigrationJob blocker = await WaitForTerminalAsync(engine, "blocker-run");
                Assert.Equal(MigrationJobStatus.Completed, blocker.Status);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Cancel_ThenResume_CompletesWithoutLosingRows()
        {
            // Assumption: cancelling after a saved checkpoint leaves target and checkpoint in step, and resume writes every remaining row.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 8);
                FileJobStore fileStore = new FileJobStore(Path.Combine(dir, "jobs"));
                CancelOnCheckpointStore store = new CancelOnCheckpointStore(fileStore);
                MigrationEngine engine = new MigrationEngine(store);
                string runId = "cancel-resume-run";
                store.SetOnCheckpoint(id => engine.Cancel(id));

                Task<MigrationJob> apply = engine.ApplyWithRunIdAsync(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, CancellationToken.None);
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await apply);

                MigrationJob cancelled = engine.Status(runId);
                Assert.Equal(MigrationJobStatus.Cancelled, cancelled.Status);
                Assert.True(cancelled.LastProcessedIndex > 0);
                Assert.True(cancelled.LastProcessedIndex < 8);
                Assert.True(File.Exists(plan.TargetPath));

                MigrationJob resumed = await engine.ResumeAsync(runId, plan, plan.ComputeDigest(), CancellationToken.None);
                Assert.Equal(MigrationJobStatus.Completed, resumed.Status);
                Assert.Equal(8, resumed.Counts.Written);
                string[] lines = await File.ReadAllLinesAsync(plan.TargetPath);
                Assert.Equal(8, lines.Length);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task DryRun_MatchesApplyCounts()
        {
            // Assumption: dry-run uses the same record logic as apply for duplicates and missing keys.
            string dir = TestFiles.TempDir();
            try
            {
                string[] lines =
                {
                    "{\"id\":\"1\",\"value\":\"a\"}",
                    "{\"id\":\"1\",\"value\":\"b\"}",
                    "{\"value\":\"no-key\"}",
                    "{\"id\":null,\"value\":\"null-key\"}",
                };
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlanFromLines(dir, lines);
                MigrationCounts dryRun = MigrationEngine.DryRun(plan);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationJob applied = await engine.ApplyAsync(plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, default);
                Assert.Equal(4, dryRun.SourceRows);
                Assert.Equal(1, dryRun.Written);
                Assert.Equal(1, dryRun.Skipped);
                Assert.Equal(2, dryRun.Failed);
                Assert.Equal(dryRun.Written, applied.Counts.Written);
                Assert.Equal(dryRun.Skipped, applied.Counts.Skipped);
                Assert.Equal(dryRun.Failed, applied.Counts.Failed);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void DryRun_ProducesZeroWrites()
        {
            // Assumption: dry-run computes counts without writing the target.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 5);
                string target = plan.TargetPath;
                MigrationCounts counts = MigrationEngine.DryRun(plan);
                Assert.Equal(5, counts.SourceRows);
                Assert.False(File.Exists(target));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void InvalidRunId_WithDotDot_Throws()
        {
            // Assumption: a run id containing ".." is rejected.
            Assert.Throws<ArgumentException>(() => RunId.Validate(".."));
        }

        [Fact]
        public void InvalidRunId_WithPathSeparator_Throws()
        {
            // Assumption: a run id containing path separator is rejected.
            Assert.Throws<ArgumentException>(() => RunId.Validate("sub/dir"));
        }

        [Fact]
        public void PathSecurity_AcceptsRootWithTrailingSeparator()
        {
            // Assumption: an allowed root with a trailing separator still allows paths under it.
            Assert.True(PathSecurity.IsAllowed("/tmp/work/file.txt", new string[] { "/tmp/work/" }));
        }

        [Fact]
        public void PathSecurity_AllowedRoot()
        {
            // Assumption: a path inside an allowed root is accepted.
            Assert.True(PathSecurity.IsAllowed("/tmp/work/file.txt", new string[] { "/tmp/work" }));
        }

        [Fact]
        public void PathSecurity_RejectsSiblingPrefix()
        {
            // Assumption: an allowed root /data does not allow sibling /data2.
            Assert.False(PathSecurity.IsAllowed("/data2/file.jsonl", new string[] { "/data" }));
        }

        [Fact]
        public void PathSecurity_RejectsSymlinkOutsideRoot()
        {
            // Assumption: a symbolic link inside an allowed root cannot reach a file outside it.
            string dir = TestFiles.TempDir();
            try
            {
                string allowed = Path.Combine(dir, "allowed");
                string outside = Path.Combine(dir, "outside");
                Directory.CreateDirectory(allowed);
                Directory.CreateDirectory(outside);
                File.WriteAllText(Path.Combine(outside, "secret.txt"), "secret");
                Directory.CreateSymbolicLink(Path.Combine(allowed, "link"), outside);
                Assert.False(PathSecurity.IsAllowed(Path.Combine(allowed, "link", "secret.txt"), new string[] { allowed }));
                Assert.True(PathSecurity.IsAllowed(Path.Combine(allowed, "ok.txt"), new string[] { allowed }));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void PathSecurity_RejectsTraversal()
        {
            // Assumption: traversal paths are rejected.
            Assert.False(PathSecurity.IsAllowed("/tmp/../etc/passwd", new string[] { "/tmp" }));
        }

        [Fact]
        public void Preview_ProducesZeroWrites()
        {
            // Assumption: preview reads source rows but never creates the target file.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 5);
                string target = plan.TargetPath;
                System.Collections.Generic.List<JsonObject> preview = MigrationEngine.Preview(plan);
                Assert.Equal(2, preview.Count);
                Assert.False(File.Exists(target));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Resume_RejectsWrongDigest()
        {
            // Assumption: resume validates the approved digest against the plan.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                MigrationJob pending = new MigrationJob
                {
                    RunId = "pending-run",
                    PlanDigest = plan.ComputeDigest(),
                    PlanPath = plan.SourcePath,
                    Status = MigrationJobStatus.Pending,
                };
                engine.StoreJob(pending);
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await engine.ResumeAsync("pending-run", plan, "bad-digest", CancellationToken.None));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task ReusedRunId_AfterCompletion_Rejected()
        {
            // Assumption: applying with a run id that already completed is refused.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                string runId = "reused-run";
                MigrationJob first = await engine.ApplyWithRunIdAsync(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, CancellationToken.None);
                Assert.Equal(MigrationJobStatus.Completed, first.Status);

                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () => await engine.ApplyWithRunIdAsync(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, CancellationToken.None));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task SecondApply_OnActiveRunId_Rejected()
        {
            // Assumption: a second apply on an active run id is rejected while the first job holds the slot.
            string dir = TestFiles.TempDir();
            using ManualResetEventSlim started = new ManualResetEventSlim(false);
            using ManualResetEventSlim release = new ManualResetEventSlim(false);
            string runId = "active-run-id";
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 4);
                BlockingStore store = new BlockingStore(new FileJobStore(Path.Combine(dir, "jobs")), runId, started, release);
                MigrationEngine engine = new MigrationEngine(store);

                MigrationJob first = engine.StartApply(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode);
                Assert.Equal(MigrationJobStatus.Running, first.Status);
                Assert.True(started.Wait(TimeSpan.FromSeconds(10)));
                Assert.Throws<InvalidOperationException>(() => engine.StartApply(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode));
                release.Set();
                MigrationJob completed = await WaitForTerminalAsync(engine, runId);
                Assert.Equal(MigrationJobStatus.Completed, completed.Status);
            }
            finally
            {
                release.Set();
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task StartApply_BoundedConcurrencyCompletesBothJobs()
        {
            // Assumption: a single-job limit queues the second job and both complete.
            string dir = TestFiles.TempDir();
            try
            {
                string dirA = Path.Combine(dir, "a");
                string dirB = Path.Combine(dir, "b");
                Directory.CreateDirectory(dirA);
                Directory.CreateDirectory(dirB);
                AnointedAutomation.ETL.Recipes.MigrationPlan planA = CreatePlan(dirA, 4);
                AnointedAutomation.ETL.Recipes.MigrationPlan planB = CreatePlan(dirB, 4);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")), 1);

                engine.StartApply("one-run", planA, planA.ComputeDigest(), planA.TargetPath, planA.Mode);
                engine.StartApply("two-run", planB, planB.ComputeDigest(), planB.TargetPath, planB.Mode);
                MigrationJob jobOne = await WaitForTerminalAsync(engine, "one-run");
                MigrationJob jobTwo = await WaitForTerminalAsync(engine, "two-run");

                Assert.Equal(MigrationJobStatus.Completed, jobOne.Status);
                Assert.Equal(MigrationJobStatus.Completed, jobTwo.Status);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task StartApply_ConcurrentJobsBothComplete()
        {
            // Assumption: two background jobs submitted together both finish and write their own complete targets.
            string dir = TestFiles.TempDir();
            try
            {
                string dirA = Path.Combine(dir, "a");
                string dirB = Path.Combine(dir, "b");
                Directory.CreateDirectory(dirA);
                Directory.CreateDirectory(dirB);
                AnointedAutomation.ETL.Recipes.MigrationPlan planA = CreatePlan(dirA, 6);
                AnointedAutomation.ETL.Recipes.MigrationPlan planB = CreatePlan(dirB, 6);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));

                engine.StartApply("run-a", planA, planA.ComputeDigest(), planA.TargetPath, planA.Mode);
                engine.StartApply("run-b", planB, planB.ComputeDigest(), planB.TargetPath, planB.Mode);
                MigrationJob jobA = await WaitForTerminalAsync(engine, "run-a");
                MigrationJob jobB = await WaitForTerminalAsync(engine, "run-b");

                Assert.Equal(MigrationJobStatus.Completed, jobA.Status);
                Assert.Equal(MigrationJobStatus.Completed, jobB.Status);
                Assert.Equal(6, jobA.Counts.Written);
                Assert.Equal(6, jobB.Counts.Written);
                Assert.Equal(6, (await File.ReadAllLinesAsync(planA.TargetPath)).Length);
                Assert.Equal(6, (await File.ReadAllLinesAsync(planB.TargetPath)).Length);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Status_UnknownRunId_Throws()
        {
            // Assumption: an unknown run id is rejected.
            string dir = TestFiles.TempDir();
            try
            {
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                Assert.Throws<InvalidOperationException>(() => engine.Status("missing"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task UnknownCommitOutcome_BlocksResumeUntilReconcile()
        {
            // Assumption: a job with an unknown outcome cannot resume until reconciliation proves the target matches.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 2);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                await engine.ApplyAsync(plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, default);
                MigrationJob unknown = new MigrationJob
                {
                    RunId = "unknown-outcome-run",
                    PlanDigest = plan.ComputeDigest(),
                    PlanPath = plan.SourcePath,
                    Status = MigrationJobStatus.Pending,
                    Counts = new MigrationCounts { Unknown = 1 },
                };
                engine.StoreJob(unknown);
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await engine.ResumeAsync("unknown-outcome-run", plan, plan.ComputeDigest(), CancellationToken.None));
                MigrationJob reconciled = engine.Reconcile("unknown-outcome-run", plan);
                Assert.Equal(0, reconciled.Counts.Unknown);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task Verify_AfterCleanApply_ReturnsTrue()
        {
            // Assumption: verify succeeds after a clean apply and prints a result from the CLI.
            string dir = TestFiles.TempDir();
            try
            {
                AnointedAutomation.ETL.Recipes.MigrationPlan plan = CreatePlan(dir, 4);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                await engine.ApplyAsync(plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode, default);
                Assert.True(MigrationEngine.Verify(plan));

                string planFile = Path.Combine(dir, "plan.json");
                plan.Save(planFile);
                StringWriter output = new StringWriter();
                int exit = await MigrationCli.Run(new[] { "verify", "--plan", planFile }, new StringReader(string.Empty), output, new StringWriter(), CancellationToken.None);
                Assert.Equal(MigrationCli.ExitSuccess, exit);
                Assert.Contains("verified", output.ToString(), StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        private static AnointedAutomation.ETL.Recipes.MigrationPlan BuildPlan(string dir, string source)
        {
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

            return BuildPlan(dir, source);
        }

        private static AnointedAutomation.ETL.Recipes.MigrationPlan CreatePlanFromLines(string dir, string[] lines)
        {
            string source = Path.Combine(dir, "source.jsonl");
            File.WriteAllLines(source, lines);
            return BuildPlan(dir, source);
        }

        private static async Task<MigrationJob> WaitForTerminalAsync(MigrationEngine engine, string runId)
        {
            for (int i = 0; i < 500; i++)
            {
                MigrationJob job = engine.Status(runId);
                if (job.Status == MigrationJobStatus.Completed || job.Status == MigrationJobStatus.Failed || job.Status == MigrationJobStatus.Cancelled)
                {
                    return job;
                }

                await Task.Delay(10);
            }

            throw new InvalidOperationException("Timed out waiting for run " + runId + ".");
        }

        private sealed class BlockingStore : IJobStore
        {
            private readonly string blockingRunId;
            private readonly IJobStore inner;
            private readonly ManualResetEventSlim release;
            private readonly ManualResetEventSlim started;

            public BlockingStore(IJobStore inner, string blockingRunId, ManualResetEventSlim started, ManualResetEventSlim release)
            {
                this.inner = inner;
                this.blockingRunId = blockingRunId;
                this.started = started;
                this.release = release;
            }

            public void ClearCancel(string runId)
            {
                this.inner.ClearCancel(runId);
            }

            public bool IsCancelRequested(string runId)
            {
                return this.inner.IsCancelRequested(runId);
            }

            public string[] List()
            {
                return this.inner.List();
            }

            public MigrationJob? Load(string runId)
            {
                return this.inner.Load(runId);
            }

            public void RequestCancel(string runId)
            {
                this.inner.RequestCancel(runId);
            }

            public void Save(MigrationJob job)
            {
                this.inner.Save(job);
                if (string.Equals(job.RunId, this.blockingRunId, StringComparison.Ordinal)
                    && job.Status == MigrationJobStatus.Running
                    && job.LastProcessedIndex > 0)
                {
                    this.started.Set();
                    this.release.Wait(TimeSpan.FromSeconds(10));
                }
            }
        }

        private sealed class CancelOnCheckpointStore : IJobStore
        {
            private readonly IJobStore inner;
            private bool triggered;
            private Action<string>? onCheckpoint;

            public CancelOnCheckpointStore(IJobStore inner)
            {
                this.inner = inner;
            }

            public void ClearCancel(string runId)
            {
                this.inner.ClearCancel(runId);
            }

            public bool IsCancelRequested(string runId)
            {
                return this.inner.IsCancelRequested(runId);
            }

            public string[] List()
            {
                return this.inner.List();
            }

            public MigrationJob? Load(string runId)
            {
                return this.inner.Load(runId);
            }

            public void RequestCancel(string runId)
            {
                this.inner.RequestCancel(runId);
            }

            public void Save(MigrationJob job)
            {
                this.inner.Save(job);
                Action<string>? callback = this.onCheckpoint;
                if (!this.triggered && job.Status == MigrationJobStatus.Running && job.LastProcessedIndex > 0 && callback != null)
                {
                    this.triggered = true;
                    callback(job.RunId);
                }
            }

            public void SetOnCheckpoint(Action<string> callback)
            {
                this.onCheckpoint = callback;
            }
        }
    }
}
