// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Cli;
using Xunit;

namespace AnointedAutomation.ETL.Cli.Tests
{
    public class MigrationEngineTests
    {




        [Fact]
        public void Apply_RejectsAlteredDigest()
        {
            // Assumption: an altered plan digest is rejected before any write.
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                Assert.Throws<InvalidOperationException>(() => engine.ApplyAsync(plan, "bad", plan.TargetPath, plan.Mode, default).GetAwaiter().GetResult());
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
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 5);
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
        public void Cancel_QueuedJob_EndsCancelled()
        {
            // Assumption: cancelling a queued job sets its status to Cancelled.
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                string runId = "cancel-queued-run";
                MigrationJob job = engine.StartApply(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode);
                Assert.Equal(MigrationJobStatus.Running, job.Status);

                engine.Cancel(runId);
                MigrationJob cancelled = engine.Status(runId);
                Assert.Equal(MigrationJobStatus.Cancelled, cancelled.Status);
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
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 8);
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

                MigrationJob resumed = await engine.ResumeAsync(runId, plan, CancellationToken.None);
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
        public void DryRun_ProducesZeroWrites()
        {
            // Assumption: dry-run computes counts without writing the target.
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 5);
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
            string dir = TempDir();
            try
            {
                Assert.Throws<ArgumentException>(() => MigrationEngine.ValidateRunId(".."));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void InvalidRunId_WithPathSeparator_Throws()
        {
            // Assumption: a run id containing path separator is rejected.
            string dir = TempDir();
            try
            {
                Assert.Throws<ArgumentException>(() => MigrationEngine.ValidateRunId("sub/dir"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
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
        public void PathSecurity_RejectsTraversal()
        {
            // Assumption: traversal paths are rejected.
            Assert.False(PathSecurity.IsAllowed("/tmp/../etc/passwd", new string[] { "/tmp" }));
        }

        [Fact]
        public void Preview_ProducesZeroWrites()
        {
            // Assumption: preview reads source rows but never creates the target file.
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 5);
                string target = plan.TargetPath;
                System.Collections.Generic.List<System.Text.Json.Nodes.JsonObject> preview = MigrationEngine.Preview(plan);
                Assert.Equal(2, preview.Count);
                Assert.False(File.Exists(target));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void SecondApply_OnActiveRunId_Rejected()
        {
            // Assumption: a second apply on an active run id is rejected.
            string dir = TempDir();
            try
            {
                MigrationPlan plan = CreatePlan(dir, 3);
                MigrationEngine engine = new MigrationEngine(new FileJobStore(Path.Combine(dir, "jobs")));
                string runId = "active-run-id";

                MigrationJob first = engine.StartApply(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode);
                Assert.Equal(MigrationJobStatus.Running, first.Status);

                Assert.Throws<InvalidOperationException>(() => engine.StartApply(runId, plan, plan.ComputeDigest(), plan.TargetPath, plan.Mode));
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
            string dir = TempDir();
            try
            {
                string dirA = Path.Combine(dir, "a");
                string dirB = Path.Combine(dir, "b");
                Directory.CreateDirectory(dirA);
                Directory.CreateDirectory(dirB);
                MigrationPlan planA = CreatePlan(dirA, 6);
                MigrationPlan planB = CreatePlan(dirB, 6);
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
            string dir = TempDir();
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

        private static MigrationPlan CreatePlan(string dir, int count)
        {
            string source = Path.Combine(dir, "source.jsonl");
            using (StreamWriter writer = new StreamWriter(source))
            {
                for (int i = 0; i < count; i++)
                {
                    writer.WriteLine("{\"id\":\"" + i.ToString() + "\",\"value\":\"v" + i.ToString() + "\"}");
                }
            }

            string target = Path.Combine(dir, "target.jsonl");
            return new MigrationPlan
            {
                SourcePath = source,
                SourceFormat = "jsonl",
                TargetPath = target,
                TargetFormat = "jsonl",
                Mode = "insert",
                BatchSize = 2,
                PreviewCount = 2,
                TargetKey = "id",
            };
        }

        private static string TempDir()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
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

        private sealed class CancelOnCheckpointStore : IJobStore
        {
            private readonly IJobStore inner;
            private bool triggered;
            private Action<string>? onCheckpoint;

            public CancelOnCheckpointStore(IJobStore inner)
            {
                this.inner = inner;
            }

            public string[] List()
            {
                return this.inner.List();
            }

            public MigrationJob? Load(string runId)
            {
                return this.inner.Load(runId);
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
