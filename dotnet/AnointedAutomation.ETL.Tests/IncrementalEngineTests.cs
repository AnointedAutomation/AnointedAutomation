// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for provider-neutral incremental extraction: overlap dedupe, gated watermarks, tombstones, backfills and resume.</summary>
    public sealed class IncrementalEngineTests
    {
        /// <summary>Proves a first incremental run writes every row, advances the watermark only after verification, and persists a checkpoint.</summary>
        [Fact]
        public async Task IncrementalRun_WritesRowsAndAdvancesVerifiedWatermark()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 5), IncrementalCursor.FromSequence("5"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunSummary summary = await engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(false, true, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash()),
                CancellationToken.None);

            Assert.True(summary.Completed);
            Assert.False(summary.DryRun);
            Assert.False(summary.Resumed);
            Assert.Equal(IncrementalChangeDataCaptureMode.PollingOnly, summary.ChangeDataCaptureMode);
            Assert.False(summary.ClaimsCompleteCdc);
            Assert.Equal(5, summary.RecordsRead);
            Assert.Equal(5, summary.Written);
            Assert.Equal(0, summary.Skipped);
            Assert.Equal(0, summary.Failed);
            Assert.Equal(0, summary.Tombstones);
            Assert.Equal(IncrementalCursor.FromSequence("0"), summary.WatermarkBefore);
            Assert.Equal(IncrementalCursor.FromSequence("5"), summary.WatermarkAfter);
            Assert.True(summary.CheckpointSaved);
            Assert.True(summary.VerificationSucceeded);
            Assert.Single(summary.Windows);
            Assert.Equal(5, summary.Windows[0].RecordsRead);
            Assert.True(summary.Windows[0].Advanced);
            Assert.Equal(5, target.Stored.Count);
            Assert.Equal(new[] { "1", "2", "3", "4", "5" }, target.Stored.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray());

            IncrementalCheckpoint? checkpoint = await store.LoadIncrementalAsync(incrementalPlan.ComputePlanHash(), "fp:inc", CancellationToken.None);
            Assert.NotNull(checkpoint);
            Assert.Equal(IncrementalCursor.FromSequence("5"), checkpoint.Watermark);
            Assert.Equal(5, checkpoint.AppliedVersions.Count);
            Assert.Equal(IncrementalCursor.FromSequence("5").Canonical, checkpoint.GetAppliedCursor("5")!.Canonical);
        }

        /// <summary>Proves resume re-reads the sequence overlap and skips rows already at or ahead of their applied version.</summary>
        [Fact]
        public async Task IncrementalResume_RereadsOverlapAndSkipsAppliedVersions()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalSettings settings = SequenceSettings(sequenceOverlap: 1);
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, settings);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 5), IncrementalCursor.FromSequence("5"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunOptions options = new IncrementalRunOptions(false, true, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash());
            IncrementalRunSummary first = await engine.RunIncrementalAsync(incrementalPlan, source, target, options, CancellationToken.None);
            Assert.Equal(5, first.Written);
            Assert.Equal(IncrementalCursor.FromSequence("5"), first.WatermarkAfter);

            source.Add(MakeRecord("6", "6"));
            source.UpperBound = IncrementalCursor.FromSequence("6");

            IncrementalRunSummary resumed = await engine.RunIncrementalAsync(incrementalPlan, source, target, options, CancellationToken.None);
            Assert.True(resumed.Resumed);
            Assert.Equal(IncrementalCursor.FromSequence("5"), resumed.WatermarkBefore);
            Assert.Equal(IncrementalCursor.FromSequence("6"), resumed.WatermarkAfter);
            Assert.Equal(1, resumed.Written);
            Assert.Fail("diag2 read=" + resumed.RecordsRead + " written=" + resumed.Written + " skipped=" + resumed.Skipped + " quarantined=" + resumed.Quarantined + " failed=" + resumed.Failed + " unresolved=" + resumed.Unresolved + " wb=" + (resumed.WatermarkBefore.HasValue ? resumed.WatermarkBefore.Value.Canonical : "-") + " wa=" + (resumed.WatermarkAfter.HasValue ? resumed.WatermarkAfter.Value.Canonical : "-"));
            Assert.Equal(2, resumed.Skipped);
            Assert.Equal(0, resumed.Failed);
            Assert.Equal(6, target.Stored.Count);
            Assert.True(resumed.CheckpointSaved);
        }

        /// <summary>Proves a dry run performs zero writes, saves no checkpoint and reports verification without advancing anything.</summary>
        [Fact]
        public async Task IncrementalDryRun_WritesNothingAndSavesNoCheckpoint()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 3), IncrementalCursor.FromSequence("3"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunSummary summary = await engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(true, false, null, IncrementalCursor.FromSequence("0"), null),
                CancellationToken.None);

            Assert.True(summary.DryRun);
            Assert.False(summary.Completed);
            Assert.False(summary.Resumed);
            Assert.Equal(3, summary.RecordsRead);
            Assert.Equal(0, summary.Written);
            Assert.Equal(3, summary.Skipped);
            Assert.True(summary.VerificationSucceeded);
            Assert.False(summary.CheckpointSaved);
            Assert.Equal(0, target.Writes);
            Assert.Empty(target.Stored);
            IncrementalCheckpoint? checkpoint = await store.LoadIncrementalAsync(incrementalPlan.ComputePlanHash(), "fp:inc", CancellationToken.None);
            Assert.Null(checkpoint);
        }

        /// <summary>Proves a failed target read-back blocks the watermark and leaves the prior checkpoint untouched.</summary>
        [Fact]
        public async Task IncrementalVerificationFailure_DoesNotAdvanceWatermarkOrSaveCheckpoint()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalSettings settings = SequenceSettings();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, settings);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 2), IncrementalCursor.FromSequence("2"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunOptions options = new IncrementalRunOptions(false, true, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash());
            IncrementalRunSummary first = await engine.RunIncrementalAsync(incrementalPlan, source, target, options, CancellationToken.None);
            Assert.True(first.Completed);
            Assert.Equal(IncrementalCursor.FromSequence("2"), first.WatermarkAfter);

            source.Add(MakeRecord("3", "3"));
            source.UpperBound = IncrementalCursor.FromSequence("3");
            target.MissingReadBackKeys.Add("3");

            IncrementalRunSummary second = await engine.RunIncrementalAsync(incrementalPlan, source, target, options, CancellationToken.None);
            Assert.False(second.Completed);
            Assert.False(second.VerificationSucceeded);
            Assert.False(second.CheckpointSaved);
            Assert.Equal(1, second.Written);
            Assert.Equal(0, second.Skipped);
            Assert.Equal(0, second.Failed);
            Assert.Equal(IncrementalCursor.FromSequence("2"), second.WatermarkBefore);
            Assert.Equal(IncrementalCursor.FromSequence("2"), second.WatermarkAfter);
            Assert.NotNull(second.BlockingReason);
            Assert.Contains("read-back verification failed", second.BlockingReason, StringComparison.Ordinal);

            IncrementalCheckpoint? checkpoint = await store.LoadIncrementalAsync(incrementalPlan.ComputePlanHash(), "fp:inc", CancellationToken.None);
            Assert.NotNull(checkpoint);
            Assert.Equal(IncrementalCursor.FromSequence("2"), checkpoint.Watermark);
        }

        /// <summary>Proves an explicit tombstone is recorded as a non-delete and leaves any existing target row untouched.</summary>
        [Fact]
        public async Task Incremental_TombstoneIsRecordedAndDoesNotDelete()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            List<IncrementalRecord> records = SequenceRecords(1, 4);
            records[2] = new IncrementalRecord(
                new SourceRecord("3", new JsonObject { ["id"] = "3", ["name"] = "Deleted" }),
                IncrementalCursor.FromSequence("3"),
                isTombstone: true);
            FakeIncrementalSource source = new FakeIncrementalSource(records, IncrementalCursor.FromSequence("4"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            target.Seed("3", new JsonObject { ["id"] = "3", ["name"] = "Old" });
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunSummary summary = await engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(false, false, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash()),
                CancellationToken.None);

            Assert.True(summary.Completed);
            Assert.Equal(1, summary.Tombstones);
            Assert.Equal(3, summary.Written);
            Assert.Single(summary.TombstoneRows);
            RowResult tombstone = summary.TombstoneRows[0];
            Assert.Equal("3", tombstone.SourceId);
            Assert.Equal("tombstone-reported", tombstone.ReasonCode);
            Assert.Equal(RowOutcome.Skipped, tombstone.Outcome);
            Assert.Equal("Old", target.Stored["3"]["name"]!.GetValue<string>());
            Assert.Equal(4, target.Stored.Count);
        }

        /// <summary>Proves a resumed run skips a row whose checkpointed version is at or beyond the re-read cursor.</summary>
        [Fact]
        public async Task IncrementalResume_SkipsRowsAtOrAheadOfCheckpointedVersion()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalSettings settings = SequenceSettings(sequenceOverlap: 1);
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, settings);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 5), IncrementalCursor.FromSequence("5"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            target.Seed("1", new JsonObject { ["id"] = "1", ["name"] = "Name1" });
            target.Seed("2", new JsonObject { ["id"] = "2", ["name"] = "Name2" });
            target.Seed("3", new JsonObject { ["id"] = "3", ["name"] = "Name3" });
            target.Seed("4", new JsonObject { ["id"] = "4", ["name"] = "Name4" });
            target.Seed("5", new JsonObject { ["id"] = "5", ["name"] = "Name5" });
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            await store.SaveIncrementalAsync(
                new IncrementalCheckpoint(
                    incrementalPlan.ComputePlanHash(),
                    "fp:inc",
                    IncrementalCursor.FromSequence("3"),
                    new Dictionary<string, string>
                    {
                        ["1"] = IncrementalCursor.FromSequence("1").Canonical,
                        ["2"] = IncrementalCursor.FromSequence("2").Canonical,
                        ["3"] = IncrementalCursor.FromSequence("3").Canonical
                    }),
                CancellationToken.None);
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunSummary summary = await engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(false, true, "fp:inc", null, incrementalPlan.ComputePlanHash()),
                CancellationToken.None);

            Assert.Fail("diag read=" + summary.RecordsRead + " written=" + summary.Written + " skipped=" + summary.Skipped + " quarantined=" + summary.Quarantined + " failed=" + summary.Failed + " unresolved=" + summary.Unresolved + " resumed=" + summary.Resumed + " wb=" + (summary.WatermarkBefore.HasValue ? summary.WatermarkBefore.Value.Canonical : "-") + " wa=" + (summary.WatermarkAfter.HasValue ? summary.WatermarkAfter.Value.Canonical : "-"));
            Assert.True(summary.Resumed);
            Assert.Equal(2, summary.Written);
        }

        /// <summary>Proves an approved backfill never advances the live watermark and a later incremental run still resumes from it.</summary>
        [Fact]
        public async Task Backfill_NeverAdvancesLiveWatermarkAndIncrementalStillResumes()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalSettings settings = SequenceSettings();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, settings);
            IncrementalBackfillPlan backfill = new IncrementalBackfillPlan(IncrementalCursor.FromSequence("0"), IncrementalCursor.FromSequence("10"), 2, true);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 5), IncrementalCursor.FromSequence("5"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalRunOptions incrementalOptions = new IncrementalRunOptions(false, true, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash());
            IncrementalRunSummary live = await engine.RunIncrementalAsync(incrementalPlan, source, target, incrementalOptions, CancellationToken.None);
            Assert.True(live.Completed);
            Assert.Equal(5, live.Written);

            for (int id = 6; id <= 10; id++)
            {
                source.Add(MakeRecord(id.ToString(CultureInfo.InvariantCulture), id.ToString(CultureInfo.InvariantCulture)));
            }

            source.UpperBound = IncrementalCursor.FromSequence("10");

            IncrementalBackfillSummary backfillSummary = await engine.RunBackfillAsync(
                incrementalPlan,
                source,
                target,
                backfill,
                new IncrementalRunOptions(false, true, "fp:inc", null, null),
                CancellationToken.None);

            Assert.True(backfillSummary.Completed);
            Assert.False(backfillSummary.DryRun);
            Assert.Equal(2, backfillSummary.PartitionsTotal);
            Assert.Equal(2, backfillSummary.PartitionsCompleted);
            Assert.Equal(10, backfillSummary.RecordsRead);
            Assert.Fail(string.Join(" | ", backfillSummary.Partitions.Select(p => p.PartitionIndex + ":" + p.LowerBoundExclusive.Canonical + "->" + p.UpperBoundInclusive.Canonical + " read=" + p.RecordsRead + " written=" + p.Written + " skipped=" + p.Skipped)));
            Assert.Equal(10, backfillSummary.Written);
            Assert.Equal(0, backfillSummary.Skipped);
            Assert.Equal(0, backfillSummary.Failed);
            Assert.Equal(IncrementalCursor.FromSequence("5"), backfillSummary.LiveWatermarkBefore);
            Assert.Equal(IncrementalCursor.FromSequence("5"), backfillSummary.LiveWatermarkAfter);
            Assert.Null(backfillSummary.BlockingReason);
            Assert.Equal(10, target.Stored.Count);

            IncrementalRunSummary followUp = await engine.RunIncrementalAsync(incrementalPlan, source, target, incrementalOptions, CancellationToken.None);
            Assert.True(followUp.Resumed);
            Assert.Equal(IncrementalCursor.FromSequence("5"), followUp.WatermarkBefore);
            Assert.Equal(IncrementalCursor.FromSequence("10"), followUp.WatermarkAfter);
            Assert.Equal(5, followUp.Written);
            Assert.Equal(0, followUp.Skipped);
            Assert.Equal(10, target.Stored.Count);
        }

        /// <summary>Proves a failed backfill partition checkpoints prior partitions and resume completes the remaining range.</summary>
        [Fact]
        public async Task Backfill_ResumeAfterPartitionFailure_CompletesRemainingRange()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            IncrementalBackfillPlan backfill = new IncrementalBackfillPlan(IncrementalCursor.FromSequence("0"), IncrementalCursor.FromSequence("10"), 2, true);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 10), IncrementalCursor.FromSequence("10"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);
            IncrementalRunOptions options = new IncrementalRunOptions(false, true, "fp:inc", null, null);

            source.ThrowOnWindowCall = 2;
            await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RunBackfillAsync(incrementalPlan, source, target, backfill, options, CancellationToken.None));

            IncrementalBackfillCheckpoint? checkpoint = await store.LoadBackfillAsync(backfill.ComputeBackfillHash(), "fp:inc", CancellationToken.None);
            Assert.NotNull(checkpoint);
            Assert.False(checkpoint.Completed);
            Assert.Single(checkpoint.CompletedPartitions);
            Assert.Equal(0, checkpoint.CompletedPartitions[0].PartitionIndex);
            Assert.Equal(IncrementalCursor.FromSequence("5"), checkpoint.LastCompletedPartitionEnd);

            source.ThrowOnWindowCall = -1;
            IncrementalBackfillSummary summary = await engine.RunBackfillAsync(incrementalPlan, source, target, backfill, options, CancellationToken.None);
            Assert.True(summary.Completed);
            Assert.Equal(2, summary.PartitionsTotal);
            Assert.Equal(2, summary.PartitionsCompleted);
            Assert.Equal(0, summary.PartitionsFailed);
            Assert.Equal(10, summary.RecordsRead);
            Assert.Equal(10, summary.Written);
            Assert.Equal(2, summary.Partitions.Count);
            Assert.True(summary.CheckpointSaved);
            Assert.Equal(10, target.Stored.Count);
        }

        /// <summary>Proves an unapproved backfill range is rejected before any work.</summary>
        [Fact]
        public async Task Backfill_UnapprovedRange_IsRejected()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            IncrementalBackfillPlan backfill = new IncrementalBackfillPlan(IncrementalCursor.FromSequence("0"), IncrementalCursor.FromSequence("10"), 2, false);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 10), IncrementalCursor.FromSequence("10"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            IncrementalEngine engine = new IncrementalEngine(new InMemoryCheckpointStore());

            await Assert.ThrowsAsync<IncrementalBackfillNotApprovedException>(() => engine.RunBackfillAsync(
                incrementalPlan,
                source,
                target,
                backfill,
                new IncrementalRunOptions(false, true, "fp:inc", null, null),
                CancellationToken.None));
            Assert.Equal(0, target.Writes);
        }

        /// <summary>Proves a dry-run backfill reads the full range without writing or checkpointing.</summary>
        [Fact]
        public async Task Backfill_DryRun_WritesNothingAndSavesNoCheckpoint()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            IncrementalBackfillPlan backfill = new IncrementalBackfillPlan(IncrementalCursor.FromSequence("0"), IncrementalCursor.FromSequence("10"), 2, true);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 10), IncrementalCursor.FromSequence("10"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            IncrementalEngine engine = new IncrementalEngine(store);

            IncrementalBackfillSummary summary = await engine.RunBackfillAsync(
                incrementalPlan,
                source,
                target,
                backfill,
                new IncrementalRunOptions(true, false, "fp:inc", null, null),
                CancellationToken.None);

            Assert.True(summary.DryRun);
            Assert.Equal(10, summary.RecordsRead);
            Assert.Equal(0, summary.Written);
            Assert.Equal(10, summary.Skipped);
            Assert.Equal(0, target.Writes);
            Assert.False(summary.CheckpointSaved);
            IncrementalBackfillCheckpoint? checkpoint = await store.LoadBackfillAsync(backfill.ComputeBackfillHash(), "fp:inc", CancellationToken.None);
            Assert.Null(checkpoint);
        }

        /// <summary>Proves multi-partition backfill windows are contiguous, cover the approved range and account for every row once.</summary>
        [Fact]
        public async Task Backfill_MultiPartition_CoversRangeContiguously()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            IncrementalBackfillPlan backfill = new IncrementalBackfillPlan(IncrementalCursor.FromSequence("0"), IncrementalCursor.FromSequence("100"), 7, true);
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 100), IncrementalCursor.FromSequence("100"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            IncrementalEngine engine = new IncrementalEngine(new InMemoryCheckpointStore());

            IncrementalBackfillSummary summary = await engine.RunBackfillAsync(
                incrementalPlan,
                source,
                target,
                backfill,
                new IncrementalRunOptions(true, false, "fp:inc", null, null),
                CancellationToken.None);

            Assert.True(summary.DryRun);
            Assert.Equal(7, summary.Partitions.Count);
            Assert.Equal(7, summary.PartitionsTotal);
            Assert.Equal(100, summary.RecordsRead);
            Assert.Equal(0, summary.Written);
            Assert.Equal(100, summary.Skipped);
            Assert.Equal(IncrementalCursor.FromSequence("0"), summary.Partitions[0].LowerBoundExclusive);
            Assert.Equal(IncrementalCursor.FromSequence("100"), summary.Partitions[6].UpperBoundInclusive);
            for (int i = 1; i < summary.Partitions.Count; i++)
            {
                Assert.Equal(summary.Partitions[i - 1].UpperBoundInclusive, summary.Partitions[i].LowerBoundExclusive);
            }

            int recordsRead = 0;
            int written = 0;
            foreach (IncrementalBackfillPartitionResult partition in summary.Partitions)
            {
                recordsRead += partition.RecordsRead;
                written += partition.Written;
                Assert.Equal(partition.RecordsRead, partition.Written + partition.Skipped + partition.Quarantined + partition.Failed + partition.Unresolved + partition.Tombstones);
            }

            Assert.Equal(100, recordsRead);
            Assert.Equal(0, written);
        }

        /// <summary>Proves cancellation propagates from the source window while processing.</summary>
        [Fact]
        public async Task Incremental_Cancellation_Propagates()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 3), IncrementalCursor.FromSequence("3"));
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            IncrementalEngine engine = new IncrementalEngine(new InMemoryCheckpointStore());
            using CancellationTokenSource cts = new CancellationTokenSource();
            await cts.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(false, false, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash()),
                cts.Token));
            Assert.Equal(0, target.Writes);
        }

        /// <summary>Proves a source without an immutable key or consistent upper bound is rejected as unsupported.</summary>
        [Fact]
        public async Task Incremental_UnsupportedSourceCapabilities_Throws()
        {
            MigrationPlan plan = CreatePlan();
            IncrementalPlan incrementalPlan = new IncrementalPlan(plan, SequenceSettings());
            FakeIncrementalSource source = new FakeIncrementalSource(SequenceRecords(1, 3), IncrementalCursor.FromSequence("3"))
            {
                ImmutableKey = false
            };
            FakeIncrementalTarget target = new FakeIncrementalTarget();
            IncrementalEngine engine = new IncrementalEngine(new InMemoryCheckpointStore());

            await Assert.ThrowsAsync<IncrementalUnsupportedException>(() => engine.RunIncrementalAsync(
                incrementalPlan,
                source,
                target,
                new IncrementalRunOptions(false, false, "fp:inc", IncrementalCursor.FromSequence("0"), incrementalPlan.ComputePlanHash()),
                CancellationToken.None));
        }

        /// <summary>Proves cursor ordering, canonical round-trips and half-open window bounds are stable.</summary>
        [Fact]
        public void CursorOrderingParsingAndWindowBounds_AreStable()
        {
            IncrementalCursor later = IncrementalCursor.FromSequence("10");
            IncrementalCursor earlier = IncrementalCursor.FromSequence("9");
            Assert.True(later > earlier);
            Assert.True(earlier < later);
            Assert.Equal("seq:10", later.Canonical);
            Assert.Equal(earlier, IncrementalCursor.Parse(earlier.Canonical));

            IncrementalCursor firstTimestamp = IncrementalCursor.FromTimestamp(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), "a");
            IncrementalCursor secondTimestamp = IncrementalCursor.FromTimestamp(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), "b");
            Assert.True(firstTimestamp < secondTimestamp);
            Assert.Equal(firstTimestamp, IncrementalCursor.Parse(firstTimestamp.Canonical));
            Assert.Throws<InvalidOperationException>(() => earlier.CompareTo(firstTimestamp));

            IncrementalWindow window = new IncrementalWindow(earlier, IncrementalCursor.FromSequence("10"));
            Assert.False(window.Contains(earlier));
            Assert.True(window.Contains(IncrementalCursor.FromSequence("10")));
            Assert.False(window.Contains(IncrementalCursor.FromSequence("11")));
            Assert.False(window.Contains(IncrementalCursor.FromSequence("8")));
        }

        private static MigrationPlan CreatePlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1",
                Name = "incremental-test",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 100,
                Mappings = new List<FieldMapping> { FieldMapping.Create("id", "id"), FieldMapping.Create("name", "name") },
                TargetSchema = new List<FieldSchema>
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null)
                }
            });
        }

        private static IncrementalSettings SequenceSettings(long sequenceOverlap = 0, bool requireReadBackVerification = true)
        {
            return new IncrementalSettings(TimeSpan.Zero, sequenceOverlap, IncrementalCursor.FromSequence("-1000"), requireReadBackVerification);
        }

        private static List<IncrementalRecord> SequenceRecords(int first, int last)
        {
            List<IncrementalRecord> records = new List<IncrementalRecord>();
            for (int id = first; id <= last; id++)
            {
                records.Add(MakeRecord(id.ToString(CultureInfo.InvariantCulture), id.ToString(CultureInfo.InvariantCulture)));
            }

            return records;
        }

        private static IncrementalRecord MakeRecord(string id, string sequence, bool tombstone = false)
        {
            JsonObject data = new JsonObject
            {
                ["id"] = id,
                ["name"] = "Name" + id
            };
            return new IncrementalRecord(new SourceRecord(id, data), IncrementalCursor.FromSequence(sequence), tombstone);
        }

        private sealed class FakeIncrementalSource : IIncrementalSourceAdapter
        {
            private readonly List<IncrementalRecord> records;
            private int windowReads;

            public FakeIncrementalSource(IEnumerable<IncrementalRecord> records, IncrementalCursor upperBound)
            {
                this.records = records.OrderBy(record => record.Cursor, new CursorComparer()).ToList();
                UpperBound = upperBound;
            }

            public IncrementalCursor UpperBound { get; set; }

            public string FingerprintValue { get; set; } = "fp:inc";

            public bool ImmutableKey { get; set; } = true;

            public int ThrowOnWindowCall { get; set; } = -1;

            public void Add(IncrementalRecord record)
            {
                records.Add(record);
            }

            public IncrementalSourceCapabilities IncrementalCapabilities
            {
                get
                {
                    return new IncrementalSourceCapabilities(IncrementalCursorKind.MonotonicSequence, ImmutableKey, true, false, true);
                }
            }

            public string Name => "fake-incremental-source";

            public ProviderCapabilities Capabilities => new ProviderCapabilities(true, false, false, false, false);

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("src", new[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(FingerprintValue);
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                foreach (IncrementalRecord record in records)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return record.Record;
                }
            }

            public Task<IncrementalCursor> GetUpperBoundAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(UpperBound);
            }

            public async IAsyncEnumerable<IncrementalRecord> ReadWindowAsync(IncrementalWindow window, [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                windowReads++;
                if (windowReads == ThrowOnWindowCall)
                {
                    throw new InvalidOperationException("Injected window failure.");
                }

                foreach (IncrementalRecord record in records)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (window.Contains(record.Cursor))
                    {
                        yield return record;
                    }
                }
            }

            private sealed class CursorComparer : IComparer<IncrementalCursor>
            {
                public int Compare(IncrementalCursor? left, IncrementalCursor? right)
                {
                    if (left == null)
                    {
                        return right == null ? 0 : -1;
                    }

                    if (right == null)
                    {
                        return 1;
                    }

                    return left.CompareTo(right);
                }
            }
        }

        private sealed class FakeIncrementalTarget : ITargetAdapter
        {
            public FakeIncrementalTarget()
            {
                Stored = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
                WriteOrder = new List<string>();
                MissingReadBackKeys = new HashSet<string>(StringComparer.Ordinal);
            }

            public Dictionary<string, JsonObject> Stored { get; }

            public List<string> WriteOrder { get; }

            public HashSet<string> MissingReadBackKeys { get; }

            public int Writes { get; private set; }

            public string Name => "fake-incremental-target";

            public ProviderCapabilities Capabilities => new ProviderCapabilities(true, true, true, true, false);

            public void Seed(string targetKey, JsonObject row)
            {
                Stored[targetKey] = (JsonObject)row.DeepClone();
            }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("dst", new[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("name", FieldType.String, false, null) }));
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (MissingReadBackKeys.Contains(targetKey))
                {
                    return Task.FromResult<JsonObject?>(null);
                }

                Stored.TryGetValue(targetKey, out JsonObject? value);
                return Task.FromResult<JsonObject?>(value == null ? null : (JsonObject)value.DeepClone());
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Writes++;
                Stored[targetKey] = (JsonObject)row.DeepClone();
                WriteOrder.Add(targetKey);
                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
            }
        }
    }
}