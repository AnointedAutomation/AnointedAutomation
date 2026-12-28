// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.ETL.Cli;
using Xunit;

namespace AnointedAutomation.ETL.Cli.Tests
{
    public class JobStoreTests
    {
        [Fact]
        public void FileJobStore_CancelRequest_RoundTrips()
        {
            // Assumption: a cancel request is visible to another process and can be cleared.
            string dir = TestFiles.TempDir();
            try
            {
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                store.Save(new MigrationJob { RunId = "run-cancel", Status = MigrationJobStatus.Running });
                Assert.False(store.IsCancelRequested("run-cancel"));
                store.RequestCancel("run-cancel");
                Assert.True(store.IsCancelRequested("run-cancel"));
                store.ClearCancel("run-cancel");
                Assert.False(store.IsCancelRequested("run-cancel"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void FileJobStore_JobFileIsOwnerOnlyOnUnix()
        {
            // Assumption: on Unix the job file is created with owner-only permissions.
            string dir = TestFiles.TempDir();
            try
            {
                string jobs = Path.Combine(dir, "jobs");
                FileJobStore store = new FileJobStore(jobs);
                store.Save(new MigrationJob { RunId = "run-mode", Status = MigrationJobStatus.Pending });
                if (!OperatingSystem.IsWindows())
                {
                    UnixFileMode mode = File.GetUnixFileMode(Path.Combine(jobs, "run-mode.json"));
                    UnixFileMode groupOrOther = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
                        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
                    Assert.Equal(UnixFileMode.None, mode & groupOrOther);
                }
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void FileJobStore_RejectsInvalidInput()
        {
            // Assumption: an empty directory, run id or missing job id fails instead of using a fallback.
            string dir = TestFiles.TempDir();
            try
            {
                Assert.Throws<ArgumentException>(() => new FileJobStore(" "));
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                Assert.Throws<ArgumentException>(() => store.Load(""));
                Assert.Throws<ArgumentException>(() => store.Save(new MigrationJob()));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void FileJobStore_SaveLoadList_RoundTrips()
        {
            // Assumption: a saved job can be loaded by run id and listed, and an unknown run id is null.
            string dir = TestFiles.TempDir();
            try
            {
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                MigrationJob job = new MigrationJob
                {
                    RunId = "run-1",
                    PlanDigest = "digest",
                    PlanPath = "/tmp/plan.json",
                    Status = MigrationJobStatus.Running,
                    Counts = new MigrationCounts { SourceRows = 3, Written = 2 },
                };
                store.Save(job);

                MigrationJob? loaded = store.Load("run-1");
                if (loaded == null)
                {
                    throw new InvalidOperationException("Saved job was not found.");
                }

                Assert.Equal("run-1", loaded.RunId);
                Assert.Equal("digest", loaded.PlanDigest);
                Assert.Equal(MigrationJobStatus.Running, loaded.Status);
                Assert.Equal(2, loaded.Counts.Written);
                Assert.Contains("run-1", store.List());
                Assert.Null(store.Load("missing"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
