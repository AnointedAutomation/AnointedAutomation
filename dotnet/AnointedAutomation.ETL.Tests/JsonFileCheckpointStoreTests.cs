// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the durable, file-based checkpoint store.</summary>
    public sealed class JsonFileCheckpointStoreTests
    {
        /// <summary>Proves a saved checkpoint loads back with plan hash, fingerprint, last id and every row intact.</summary>
        [Fact]
        public async Task SaveAndLoad_RoundTripPreservesCheckpoint()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint checkpoint = CreateCheckpoint("plan-hash", "fp:1", "src-3",
                    ("src-1", "tgt-1", RowOutcome.Written),
                    ("src-2", "tgt-2", RowOutcome.Failed),
                    ("src-3", null, RowOutcome.Unresolved));

                await store.SaveAsync(checkpoint, CancellationToken.None);

                MigrationCheckpoint? loaded = await store.LoadAsync("plan-hash", "fp:1", CancellationToken.None);
                Assert.NotNull(loaded);
                MigrationCheckpoint cp = loaded;
                Assert.Equal("plan-hash", cp.PlanHash);
                Assert.Equal("fp:1", cp.SourceFingerprint);
                Assert.Equal("src-3", cp.LastCommittedSourceId);
                Assert.Equal(3, cp.Rows.Count);
                Assert.Equal(RowOutcome.Written, cp.Rows[0].Outcome);
                Assert.Equal("tgt-1", cp.Rows[0].TargetKey);
                Assert.Equal(RowOutcome.Failed, cp.Rows[1].Outcome);
                Assert.Equal(RowOutcome.Unresolved, cp.Rows[2].Outcome);
                Assert.Null(cp.Rows[2].TargetKey);
                Assert.DoesNotContain(".tmp", Directory.EnumerateFiles(root).Select(p => Path.GetExtension(p)));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves loading a checkpoint that was never saved returns null instead of throwing.</summary>
        [Fact]
        public async Task LoadMissing_ReturnsNull()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);

                MigrationCheckpoint? loaded = await store.LoadAsync("plan-hash", "fp:1", CancellationToken.None);

                Assert.Null(loaded);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves a corrupt or truncated checkpoint file fails fast with a clear exception instead of returning null.</summary>
        [Fact]
        public async Task LoadCorrupt_ThrowsClearException()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint checkpoint = CreateCheckpoint("plan-hash", "fp:1", "src-1",
                    ("src-1", "tgt-1", RowOutcome.Written));

                await store.SaveAsync(checkpoint, CancellationToken.None);

                string corruptPath = Directory.EnumerateFiles(root, "*.json").First();
                await File.WriteAllTextAsync(corruptPath, "{ not valid json ");

                InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => store.LoadAsync("plan-hash", "fp:1", CancellationToken.None));
                Assert.Contains(corruptPath, error.Message, StringComparison.Ordinal);
                Assert.Contains("plan-hash", error.Message, StringComparison.Ordinal);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves loading a corrupt checkpoint logs a Warning (with the file path and plan hash) and the
        /// JsonException before it throws the clear InvalidOperationException, so the failure is never silent.</summary>
        [Fact]
        public async Task LoadCorrupt_LogsWarningWithException()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint checkpoint = CreateCheckpoint("plan-hash", "fp:1", "src-1",
                    ("src-1", "tgt-1", RowOutcome.Written));

                await store.SaveAsync(checkpoint, CancellationToken.None);

                string corruptPath = Directory.EnumerateFiles(root, "*.json").First();
                await File.WriteAllTextAsync(corruptPath, "{ not valid json ");

                List<LogMessage> captured = new List<LogMessage>();
                System.Threading.Lock gate = new();
                LogMessage.LogAddedEventHandler handler = (sender, e) =>
                {
                    lock (gate)
                    {
                        captured.Add(e.Log);
                    }
                };
                LogMessage.LogAdded += handler;

                try
                {
                    InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => store.LoadAsync("plan-hash", "fp:1", CancellationToken.None));
                    Assert.Contains(corruptPath, error.Message, StringComparison.Ordinal);
                    Assert.Contains("plan-hash", error.Message, StringComparison.Ordinal);

                    LogMessage? logged = null;
                    lock (gate)
                    {
                        foreach (LogMessage candidate in captured)
                        {
                            if (candidate.Message != null && candidate.Message.Contains("corrupt or truncated", StringComparison.Ordinal) && candidate.Message.Contains("plan-hash", StringComparison.Ordinal))
                            {
                                logged = candidate;
                            }
                        }
                    }

                    Assert.NotNull(logged);
                    Assert.Equal(MessageType.Warning, logged.messageType);
                    Assert.Contains(corruptPath, logged.Message, StringComparison.Ordinal);
                    Assert.Contains("plan-hash", logged.Message, StringComparison.Ordinal);
                    Assert.NotNull(logged.ExceptionType);
                }
                finally
                {
                    LogMessage.LogAdded -= handler;
                }
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves appending a delta merges rows by source id, replaces an existing row, adds new rows, and advances the last committed id.</summary>
        [Fact]
        public async Task Append_MergesRowsBySourceId()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint initial = CreateCheckpoint("plan-hash", "fp:1", "src-2",
                    ("src-1", "tgt-1", RowOutcome.Written),
                    ("src-2", "tgt-2", RowOutcome.Written));

                await store.SaveAsync(initial, CancellationToken.None);

                MigrationCheckpoint delta = CreateCheckpoint("plan-hash", "fp:1", "src-4",
                    ("src-2", "tgt-2-updated", RowOutcome.Failed),
                    ("src-3", "tgt-3", RowOutcome.Written),
                    ("src-4", null, RowOutcome.Unresolved));

                await store.AppendAsync(delta, CancellationToken.None);

                MigrationCheckpoint? loaded = await store.LoadAsync("plan-hash", "fp:1", CancellationToken.None);
                Assert.NotNull(loaded);
                MigrationCheckpoint cp = loaded;
                Assert.Equal(4, cp.Rows.Count);
                Assert.Equal("src-4", cp.LastCommittedSourceId);
                Assert.Equal(RowOutcome.Failed, RowById(cp, "src-2").Outcome);
                Assert.Equal("tgt-2-updated", RowById(cp, "src-2").TargetKey);
                Assert.Equal(RowOutcome.Written, RowById(cp, "src-3").Outcome);
                Assert.Equal(RowOutcome.Unresolved, RowById(cp, "src-4").Outcome);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves a new store instance over the same directory loads a checkpoint written by a previous instance, simulating a process restart.</summary>
        [Fact]
        public async Task SurvivesRestart_SameDirectoryLoadsPreviousCheckpoint()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore first = new JsonFileCheckpointStore(root);
                MigrationCheckpoint checkpoint = CreateCheckpoint("plan-hash", "fp:1", "src-1",
                    ("src-1", "tgt-1", RowOutcome.Written));

                await first.SaveAsync(checkpoint, CancellationToken.None);

                JsonFileCheckpointStore second = new JsonFileCheckpointStore(root);
                MigrationCheckpoint? loaded = await second.LoadAsync("plan-hash", "fp:1", CancellationToken.None);
                Assert.NotNull(loaded);
                MigrationCheckpoint cp = loaded;
                Assert.Single(cp.Rows);
                Assert.Equal(RowOutcome.Written, cp.Rows[0].Outcome);

                MigrationCheckpoint appended = CreateCheckpoint("plan-hash", "fp:1", "src-2",
                    ("src-2", "tgt-2", RowOutcome.Written));
                await second.AppendAsync(appended, CancellationToken.None);

                MigrationCheckpoint? again = await first.LoadAsync("plan-hash", "fp:1", CancellationToken.None);
                Assert.NotNull(again);
                MigrationCheckpoint merged = again;
                Assert.Equal(2, merged.Rows.Count);
                Assert.Equal("src-2", merged.LastCommittedSourceId);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves appending to a store with no existing file creates the checkpoint from the delta.</summary>
        [Fact]
        public async Task AppendToMissing_CreatesCheckpoint()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint delta = CreateCheckpoint("plan-hash", "fp:1", "src-1",
                    ("src-1", "tgt-1", RowOutcome.Written));

                await store.AppendAsync(delta, CancellationToken.None);

                MigrationCheckpoint? loaded = await store.LoadAsync("plan-hash", "fp:1", CancellationToken.None);
                Assert.NotNull(loaded);
                MigrationCheckpoint cp = loaded;
                Assert.Single(cp.Rows);
                Assert.Equal("src-1", cp.LastCommittedSourceId);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves invalid arguments fail closed.</summary>
        [Fact]
        public async Task InvalidArguments_Throw()
        {
            string root = TempDir();
            try
            {
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);

                await Assert.ThrowsAsync<ArgumentNullException>(() => store.SaveAsync(null!, CancellationToken.None));
                await Assert.ThrowsAsync<ArgumentNullException>(() => store.AppendAsync(null!, CancellationToken.None));
                await Assert.ThrowsAsync<ArgumentException>(() => store.LoadAsync(string.Empty, "fp:1", CancellationToken.None));
                await Assert.ThrowsAsync<ArgumentException>(() => store.LoadAsync("plan-hash", string.Empty, CancellationToken.None));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves an empty root path is rejected.</summary>
        [Fact]
        public void EmptyRootPath_Throws()
        {
            Assert.Throws<ArgumentException>(() => new JsonFileCheckpointStore(string.Empty));
            Assert.Throws<ArgumentException>(() => new JsonFileCheckpointStore("   "));
        }

        private static string TempDir()
        {
            return Path.Combine(Path.GetTempPath(), "etl-checkpoint-test-" + Guid.NewGuid().ToString("N"));
        }

        private static MigrationCheckpoint CreateCheckpoint(string planHash, string sourceFingerprint, string lastCommittedSourceId, params (string sourceId, string? targetKey, RowOutcome outcome)[] rows)
        {
            List<RowResult> rowResults = new List<RowResult>(rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                (string sourceId, string? targetKey, RowOutcome outcome) row = rows[i];
                rowResults.Add(new RowResult(row.sourceId, row.targetKey, row.outcome, "reason", "message", null));
            }

            return new MigrationCheckpoint(planHash, sourceFingerprint, lastCommittedSourceId, rowResults);
        }

        private static RowResult RowById(MigrationCheckpoint checkpoint, string sourceId)
        {
            for (int i = 0; i < checkpoint.Rows.Count; i++)
            {
                RowResult row = checkpoint.Rows[i];
                if (string.Equals(row.SourceId, sourceId, StringComparison.Ordinal))
                {
                    return row;
                }
            }

            throw new InvalidOperationException("Checkpoint does not contain source id '" + sourceId + "'.");
        }
    }
}
