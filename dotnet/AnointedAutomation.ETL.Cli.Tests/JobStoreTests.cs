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
        public void FileJobStore_RejectsInvalidInput()
        {
            // Assumption: an empty directory, run id or missing job id fails instead of using a fallback.
            string dir = TempDir();
            try
            {
                Assert.Throws<ArgumentException>(() => new FileJobStore(" "));
                FileJobStore store = new FileJobStore(Path.Combine(dir, "jobs"));
                Assert.Throws<ArgumentException>(() => store.Load(""));
                Assert.Throws<InvalidOperationException>(() => store.Save(new MigrationJob()));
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
            string dir = TempDir();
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

        private static string TempDir()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
