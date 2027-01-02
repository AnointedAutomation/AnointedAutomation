// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AnointedAutomation.ETL
{
    /// <summary>The kind of a bounded metrics event.</summary>
    public enum MetricsEventKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,
        /// <summary>A run phase started.</summary>
        PhaseStarted = 1,
        /// <summary>A run phase completed.</summary>
        PhaseCompleted = 2,
        /// <summary>A batch of rows was processed.</summary>
        RowsProcessed = 3,
        /// <summary>A throughput sample (rows per second).</summary>
        ThroughputSample = 4,
        /// <summary>Rejected row count (failed/invalid).</summary>
        RejectedCount = 5,
        /// <summary>Duplicate row count.</summary>
        DuplicateCount = 6,
        /// <summary>Unknown-outcome row count.</summary>
        UnknownOutcomeCount = 7,
        /// <summary>A capability check outcome.</summary>
        CapabilityCheck = 8,
        /// <summary>A verification outcome.</summary>
        VerificationOutcome = 9,
        /// <summary>Source freshness (age of the source snapshot).</summary>
        Freshness = 10,
        /// <summary>Checkpoint age since the last committed batch.</summary>
        CheckpointAge = 11,
    }

    /// <summary>A bounded, caller-owned metrics event.
    /// <para>Events carry only counts, hashes, reason codes, and phase names. They never carry raw
    /// source/target ids, DSNs, connection strings, credentials, or business values, so they are
    /// safe to ship through caller-owned instrumentation.</para></summary>
    public sealed class MetricsEvent
    {
        /// <summary>Creates a metrics event.</summary>
        public MetricsEvent(MetricsEventKind kind, string phase, int count, long elapsedMilliseconds, double throughputRowsPerSecond, DateTimeOffset timestamp, string? detail = null)
        {
            if (kind == MetricsEventKind.Unknown) { throw new ArgumentException("The event kind must be specified.", nameof(kind)); }
            if (string.IsNullOrWhiteSpace(phase)) { throw new ArgumentException("The phase must not be empty.", nameof(phase)); }
            if (count < 0) { throw new ArgumentOutOfRangeException(nameof(count), "Count must not be negative."); }
            if (elapsedMilliseconds < 0) { throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds), "Elapsed milliseconds must not be negative."); }
            if (throughputRowsPerSecond < 0) { throw new ArgumentOutOfRangeException(nameof(throughputRowsPerSecond), "Throughput must not be negative."); }

            Kind = kind;
            Phase = phase;
            Count = count;
            ElapsedMilliseconds = elapsedMilliseconds;
            ThroughputRowsPerSecond = throughputRowsPerSecond;
            Timestamp = timestamp;
            Detail = detail;
        }

        /// <summary>Gets the event kind.</summary>
        public MetricsEventKind Kind { get; }
        /// <summary>Gets the run phase the event belongs to.</summary>
        public string Phase { get; }
        /// <summary>Gets the counted quantity (rows, failures, duplicates, unknown outcomes).</summary>
        public int Count { get; }
        /// <summary>Gets the elapsed time in milliseconds for the phase or sample window.</summary>
        public long ElapsedMilliseconds { get; }
        /// <summary>Gets the throughput sample in rows per second.</summary>
        public double ThroughputRowsPerSecond { get; }
        /// <summary>Gets the event time (UTC).</summary>
        public DateTimeOffset Timestamp { get; }
        /// <summary>Gets an optional safe detail code (reason/outcome code), never a raw id or value.</summary>
        public string? Detail { get; }
    }

    /// <summary>Caller-owned instrumentation sink. The engine pushes bounded metrics events here;
    /// the caller decides where they go (logs, metrics, console). No telemetry vendor is implied.</summary>
    public interface IRunInstrumentation
    {
        /// <summary>Records a metrics event.</summary>
        /// <param name="e">The event to record.</param>
        void Record(MetricsEvent e);
    }

    /// <summary>A bounded aggregate snapshot of run metrics produced from recorded events.</summary>
    public sealed class RunMetrics
    {
        /// <summary>Creates a metrics snapshot.</summary>
        public RunMetrics(IReadOnlyList<MetricsEvent> events)
        {
            if (events == null) { throw new ArgumentNullException(nameof(events)); }

            Events = new ReadOnlyCollection<MetricsEvent>(new List<MetricsEvent>(events));
            MetricsTally tally = Tally(events);

            TotalLatency = TimeSpan.FromMilliseconds(tally.TotalElapsed);
            ThroughputRowsPerSecond = tally.ThroughputSamples > 0 ? tally.TotalThroughput / tally.ThroughputSamples : 0;
            RejectedCount = tally.Rejected;
            DuplicateCount = tally.Duplicates;
            UnknownOutcomeCount = tally.UnknownOutcomes;
            CapabilityReadBackSupported = tally.ReadBackSupported;
            VerificationConclusion = tally.Verification;
            CheckpointAge = tally.LastCheckpoint.HasValue ? DateTimeOffset.UtcNow - tally.LastCheckpoint.Value : default;
            SourceFreshness = tally.SourceFreshness.HasValue ? DateTimeOffset.UtcNow - tally.SourceFreshness.Value : default;
        }

        private sealed class MetricsTally
        {
            public long TotalElapsed { get; set; }
            public double TotalThroughput { get; set; }
            public int ThroughputSamples { get; set; }
            public int Rejected { get; set; }
            public int Duplicates { get; set; }
            public int UnknownOutcomes { get; set; }
            public bool ReadBackSupported { get; set; }
            public VerificationConclusion Verification { get; set; }
            public DateTimeOffset? LastCheckpoint { get; set; }
            public DateTimeOffset? SourceFreshness { get; set; }
        }

        private static MetricsTally Tally(IReadOnlyList<MetricsEvent> events)
        {
            MetricsTally tally = new MetricsTally();
            tally.TotalElapsed = events.Sum(e => e.ElapsedMilliseconds);

            IEnumerable<MetricsEvent> throughputEvents = events.Where(e => e.ThroughputRowsPerSecond > 0);
            tally.TotalThroughput = throughputEvents.Sum(e => e.ThroughputRowsPerSecond);
            tally.ThroughputSamples = throughputEvents.Count();

            tally.Rejected = events.Where(e => e.Kind == MetricsEventKind.RejectedCount).Sum(e => e.Count);
            tally.Duplicates = events.Where(e => e.Kind == MetricsEventKind.DuplicateCount).Sum(e => e.Count);
            tally.UnknownOutcomes = events.Where(e => e.Kind == MetricsEventKind.UnknownOutcomeCount).Sum(e => e.Count);
            tally.ReadBackSupported = events.Any(e => e.Kind == MetricsEventKind.CapabilityCheck);
            tally.Verification = events.Any(e => e.Kind == MetricsEventKind.VerificationOutcome)
                ? VerificationConclusion.Passed
                : VerificationConclusion.Unknown;

            foreach (MetricsEvent e in events)
            {
                if (e.Kind == MetricsEventKind.CheckpointAge) { tally.LastCheckpoint = e.Timestamp; }
                if (e.Kind == MetricsEventKind.Freshness) { tally.SourceFreshness = e.Timestamp; }
            }
            return tally;
        }

        /// <summary>Gets the recorded events (bounded snapshot).</summary>
        public IReadOnlyList<MetricsEvent> Events { get; }
        /// <summary>Gets the total recorded latency across phases.</summary>
        public TimeSpan TotalLatency { get; }
        /// <summary>Gets the average throughput sample in rows per second.</summary>
        public double ThroughputRowsPerSecond { get; }
        /// <summary>Gets the rejected row count.</summary>
        public int RejectedCount { get; }
        /// <summary>Gets the duplicate row count.</summary>
        public int DuplicateCount { get; }
        /// <summary>Gets the unknown-outcome row count.</summary>
        public int UnknownOutcomeCount { get; }
        /// <summary>Gets whether target readback capability was confirmed.</summary>
        public bool CapabilityReadBackSupported { get; }
        /// <summary>Gets the verification conclusion.</summary>
        public VerificationConclusion VerificationConclusion { get; set; }
        /// <summary>Gets the age of the last checkpoint.</summary>
        public TimeSpan CheckpointAge { get; }
        /// <summary>Gets the age of the source snapshot (freshness).</summary>
        public TimeSpan SourceFreshness { get; }
    }

    /// <summary>A bounded in-memory metrics collector implementing <see cref="IRunInstrumentation"/>.
    /// <para>When capacity is reached the oldest events are dropped so memory stays bounded.</para></summary>
    public sealed class BoundedMetricsCollector : IRunInstrumentation
    {
        private readonly int capacity;
        private readonly List<MetricsEvent> events = new List<MetricsEvent>();

        /// <summary>Creates a collector.</summary>
        /// <param name="capacity">Maximum number of retained events (must be &gt; 0).</param>
        public BoundedMetricsCollector(int capacity = 1000)
        {
            if (capacity < 1) { throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero."); }
            this.capacity = capacity;
        }

        /// <summary>Records an event, dropping the oldest when capacity is reached.</summary>
        public void Record(MetricsEvent e)
        {
            if (e == null) { throw new ArgumentNullException(nameof(e)); }
            if (events.Count >= capacity) { events.RemoveAt(0); }
            events.Add(e);
        }

        /// <summary>Gets a read-only snapshot of retained events.</summary>
        public IReadOnlyList<MetricsEvent> Events
        {
            get { return new ReadOnlyCollection<MetricsEvent>(new List<MetricsEvent>(events)); }
        }

        /// <summary>Builds an aggregate snapshot from retained events.</summary>
        public RunMetrics ToSnapshot() { return new RunMetrics(Events); }
    }
}
