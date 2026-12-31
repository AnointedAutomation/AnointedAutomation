// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>The cursor policy a source advertises for incremental extraction.</summary>
    public enum IncrementalCursorKind
    {
        /// <summary>The cursor policy was not determined.</summary>
        Unknown = 0,
        /// <summary>A monotonic change sequence that never moves backwards.</summary>
        MonotonicSequence = 1,
        /// <summary>A UTC timestamp plus a unique tie-breaker key, ordered by the tuple.</summary>
        TimestampUniqueKey = 2
    }

    /// <summary>How an incremental run observes the source.</summary>
    public enum IncrementalChangeDataCaptureMode
    {
        /// <summary>The mode was not determined.</summary>
        Unknown = 0,
        /// <summary>The source is polled in overlapping windows; it cannot claim complete change data capture.</summary>
        PollingOnly = 1,
        /// <summary>The source exposes change data capture natively.</summary>
        ChangeDataCapture = 2
    }

    /// <summary>A stable, comparable cursor value.</summary>
    public sealed class IncrementalCursor : IComparable<IncrementalCursor>
    {
        /// <summary>Creates a cursor.</summary>
        /// <param name="kind">Cursor policy.</param>
        /// <param name="sequence">Monotonic sequence; required for <see cref="IncrementalCursorKind.MonotonicSequence"/>.</param>
        /// <param name="timestampUtc">UTC timestamp; required for <see cref="IncrementalCursorKind.TimestampUniqueKey"/>.</param>
        /// <param name="tieBreakerKey">Unique tie-breaker key; required for <see cref="IncrementalCursorKind.TimestampUniqueKey"/>.</param>
        public IncrementalCursor(IncrementalCursorKind kind, string? sequence, DateTimeOffset? timestampUtc, string? tieBreakerKey)
        {
            ValidateArguments(kind, sequence, timestampUtc, tieBreakerKey);
            Kind = kind;
            Sequence = sequence;
            if (timestampUtc != null)
            {
                TimestampUtc = timestampUtc.Value.ToUniversalTime();
            }
            else
            {
                TimestampUtc = null;
            }

            TieBreakerKey = tieBreakerKey;
        }

        /// <summary>Validates cursor arguments, failing fast on an incomplete combination.</summary>
        private static void ValidateArguments(IncrementalCursorKind kind, string? sequence, DateTimeOffset? timestampUtc, string? tieBreakerKey)
        {
            if (kind == IncrementalCursorKind.Unknown)
            {
                throw new ArgumentException("The cursor kind must be specified.", nameof(kind));
            }

            if (kind == IncrementalCursorKind.MonotonicSequence)
            {
                if (string.IsNullOrWhiteSpace(sequence))
                {
                    throw new ArgumentException("A monotonic sequence cursor requires a non-empty sequence.", nameof(sequence));
                }

                if (timestampUtc != null || tieBreakerKey != null)
                {
                    throw new ArgumentException("A monotonic sequence cursor must not carry a timestamp or tie-breaker key.", nameof(timestampUtc));
                }

                return;
            }

            if (kind != IncrementalCursorKind.TimestampUniqueKey)
            {
                throw new ArgumentException("Unsupported cursor kind '" + kind + "'.", nameof(kind));
            }

            if (timestampUtc == null)
            {
                throw new ArgumentException("A timestamp cursor requires a timestamp.", nameof(timestampUtc));
            }

            if (string.IsNullOrWhiteSpace(tieBreakerKey))
            {
                throw new ArgumentException("A timestamp cursor requires a non-empty tie-breaker key.", nameof(tieBreakerKey));
            }

            if (sequence != null)
            {
                throw new ArgumentException("A timestamp cursor must not carry a sequence.", nameof(sequence));
            }
        }

        /// <summary>Creates a monotonic sequence cursor.</summary>
        /// <param name="sequence">Non-empty monotonic sequence.</param>
        public static IncrementalCursor FromSequence(string sequence)
        {
            return new IncrementalCursor(IncrementalCursorKind.MonotonicSequence, sequence, null, null);
        }

        /// <summary>Creates a timestamp plus tie-breaker cursor.</summary>
        /// <param name="timestampUtc">Instant; normalized to UTC.</param>
        /// <param name="tieBreakerKey">Unique tie-breaker key.</param>
        public static IncrementalCursor FromTimestamp(DateTimeOffset timestampUtc, string tieBreakerKey)
        {
            return new IncrementalCursor(IncrementalCursorKind.TimestampUniqueKey, null, timestampUtc, tieBreakerKey);
        }

        /// <summary>Parses a cursor produced by <see cref="Canonical"/>.</summary>
        /// <param name="canonical">Canonical text.</param>
        /// <returns>The cursor.</returns>
        public static IncrementalCursor Parse(string canonical)
        {
            if (string.IsNullOrWhiteSpace(canonical))
            {
                throw new ArgumentException("The canonical cursor must not be empty.", nameof(canonical));
            }

            if (canonical.StartsWith("seq:", StringComparison.Ordinal))
            {
                return new IncrementalCursor(IncrementalCursorKind.MonotonicSequence, canonical.Substring(4), null, null);
            }

            if (canonical.StartsWith("ts:", StringComparison.Ordinal))
            {
                int separator = canonical.IndexOf('|');
                if (separator < 0)
                {
                    throw new FormatException("The timestamp cursor '" + canonical + "' is missing its tie-breaker separator.");
                }

                string timestampText = canonical.Substring(3, separator - 3);
                string tieBreakerKey = canonical.Substring(separator + 1);
                if (!DateTimeOffset.TryParse(timestampText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset timestamp))
                {
                    throw new FormatException("The timestamp cursor '" + canonical + "' contains an invalid timestamp.");
                }

                return new IncrementalCursor(IncrementalCursorKind.TimestampUniqueKey, null, timestamp, tieBreakerKey);
            }

            throw new FormatException("The canonical cursor '" + canonical + "' is not recognized.");
        }

        /// <summary>Gets the cursor policy.</summary>
        public IncrementalCursorKind Kind { get; }

        /// <summary>Gets the monotonic sequence, or null for a timestamp cursor.</summary>
        public string? Sequence { get; }

        /// <summary>Gets the UTC timestamp, or null for a sequence cursor.</summary>
        public DateTimeOffset? TimestampUtc { get; }

        /// <summary>Gets the unique tie-breaker key, or null for a sequence cursor.</summary>
        public string? TieBreakerKey { get; }

        /// <summary>Gets a stable text form for checkpoints and logs.</summary>
        public string Canonical
        {
            get
            {
                if (Kind == IncrementalCursorKind.MonotonicSequence)
                {
                    return "seq:" + Sequence;
                }

                return "ts:" + TimestampUtc!.Value.ToString("O", CultureInfo.InvariantCulture) + "|" + TieBreakerKey;
            }
        }

        /// <summary>Compares cursors by their policy-ordered tuple.</summary>
        /// <param name="other">Cursor to compare with.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        public int CompareTo(IncrementalCursor? other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            if (Kind != other.Kind)
            {
                throw new InvalidOperationException("Cursors of different kinds cannot be ordered.");
            }

            if (Kind == IncrementalCursorKind.MonotonicSequence)
            {
                if (long.TryParse(Sequence, NumberStyles.Integer, CultureInfo.InvariantCulture, out long left) &&
                    long.TryParse(other.Sequence, NumberStyles.Integer, CultureInfo.InvariantCulture, out long right))
                {
                    return left.CompareTo(right);
                }

                return string.CompareOrdinal(Sequence, other.Sequence);
            }

            int time = TimestampUtc!.Value.CompareTo(other.TimestampUtc!.Value);
            if (time != 0)
            {
                return time;
            }

            return string.CompareOrdinal(TieBreakerKey, other.TieBreakerKey);
        }

        /// <summary>Whether the two cursors are equal by policy.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when equal.</returns>
        public static bool Equals(IncrementalCursor? left, IncrementalCursor? right)
        {
            if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
            {
                return ReferenceEquals(left, right);
            }

            if (left.Kind != right.Kind)
            {
                return false;
            }

            if (left.Kind == IncrementalCursorKind.MonotonicSequence)
            {
                return string.Equals(left.Sequence, right.Sequence, StringComparison.Ordinal);
            }

            return left.TimestampUtc!.Value.Equals(right.TimestampUtc!.Value) &&
                   string.Equals(left.TieBreakerKey, right.TieBreakerKey, StringComparison.Ordinal);
        }

        /// <summary>Override of equality by policy.</summary>
        /// <param name="obj">Object to compare with.</param>
        /// <returns>True when the cursors are equal.</returns>
        public override bool Equals(object? obj)
        {
            return obj is IncrementalCursor other && Equals(this, other);
        }

        /// <summary>Gets a hash code consistent with policy equality.</summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode()
        {
            if (Kind == IncrementalCursorKind.MonotonicSequence)
            {
                return HashCode.Combine((int)Kind, Sequence);
            }

            return HashCode.Combine((int)Kind, TimestampUtc!.Value, TieBreakerKey);
        }

        /// <summary>Compares two cursors for equality.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when equal.</returns>
        public static bool operator ==(IncrementalCursor? left, IncrementalCursor? right)
        {
            return Equals(left, right);
        }

        /// <summary>Compares two cursors for inequality.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when not equal.</returns>
        public static bool operator !=(IncrementalCursor? left, IncrementalCursor? right)
        {
            return !Equals(left, right);
        }

        /// <summary>Compares whether the left cursor precedes the right cursor.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when left precedes right.</returns>
        public static bool operator <(IncrementalCursor left, IncrementalCursor right)
        {
            return left.CompareTo(right) < 0;
        }

        /// <summary>Compares whether the left cursor precedes or equals the right cursor.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when left precedes or equals right.</returns>
        public static bool operator <=(IncrementalCursor left, IncrementalCursor right)
        {
            return left.CompareTo(right) <= 0;
        }

        /// <summary>Compares whether the left cursor follows the right cursor.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when left follows right.</returns>
        public static bool operator >(IncrementalCursor left, IncrementalCursor right)
        {
            return left.CompareTo(right) > 0;
        }

        /// <summary>Compares whether the left cursor follows or equals the right cursor.</summary>
        /// <param name="left">First cursor.</param>
        /// <param name="right">Second cursor.</param>
        /// <returns>True when left follows or equals right.</returns>
        public static bool operator >=(IncrementalCursor left, IncrementalCursor right)
        {
            return left.CompareTo(right) >= 0;
        }
    }

    /// <summary>A half-open window of cursors: lower exclusive, upper inclusive.</summary>
    public sealed class IncrementalWindow
    {
        /// <summary>Creates a window.</summary>
        /// <param name="lowerBoundExclusive">First excluded cursor.</param>
        /// <param name="upperBoundInclusive">Last included cursor.</param>
        public IncrementalWindow(IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive)
        {
            if (lowerBoundExclusive == null)
            {
                throw new ArgumentNullException(nameof(lowerBoundExclusive));
            }

            if (upperBoundInclusive == null)
            {
                throw new ArgumentNullException(nameof(upperBoundInclusive));
            }

            if (lowerBoundExclusive.Kind != upperBoundInclusive.Kind)
            {
                throw new ArgumentException("A window's bounds must use the same cursor policy.", nameof(upperBoundInclusive));
            }

            if (lowerBoundExclusive.CompareTo(upperBoundInclusive) >= 0)
            {
                throw new ArgumentException("The window lower bound must be before the upper bound.", nameof(upperBoundInclusive));
            }

            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
        }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

        /// <summary>Gets whether a cursor falls in the window.</summary>
        /// <param name="cursor">Cursor to test.</param>
        /// <returns>True when the cursor is in the window.</returns>
        public bool Contains(IncrementalCursor cursor)
        {
            if (cursor == null)
            {
                throw new ArgumentNullException(nameof(cursor));
            }

            if (cursor.Kind != LowerBoundExclusive.Kind)
            {
                return false;
            }

            return LowerBoundExclusive.CompareTo(cursor) < 0 && cursor.CompareTo(UpperBoundInclusive) <= 0;
        }
    }

    /// <summary>Capabilities an incremental source must advertise.</summary>
    public sealed class IncrementalSourceCapabilities
    {
        /// <summary>Creates capabilities.</summary>
        /// <param name="cursorKind">Cursor policy.</param>
        /// <param name="immutableKey">True when the source key never changes.</param>
        /// <param name="consistentUpperBound">True when the source can provide a consistent upper bound.</param>
        /// <param name="supportsChangeDataCapture">True when the source exposes native change data capture.</param>
        /// <param name="supportsTombstones">True when the source can emit explicit tombstones.</param>
        public IncrementalSourceCapabilities(IncrementalCursorKind cursorKind, bool immutableKey, bool consistentUpperBound, bool supportsChangeDataCapture, bool supportsTombstones)
        {
            if (cursorKind == IncrementalCursorKind.Unknown)
            {
                throw new ArgumentException("The incremental cursor kind must be specified.", nameof(cursorKind));
            }

            CursorKind = cursorKind;
            ImmutableKey = immutableKey;
            ConsistentUpperBound = consistentUpperBound;
            SupportsChangeDataCapture = supportsChangeDataCapture;
            SupportsTombstones = supportsTombstones;
        }

        /// <summary>Gets the cursor policy.</summary>
        public IncrementalCursorKind CursorKind { get; }

        /// <summary>Gets whether the source key is immutable.</summary>
        public bool ImmutableKey { get; }

        /// <summary>Gets whether a consistent upper bound is available.</summary>
        public bool ConsistentUpperBound { get; }

        /// <summary>Gets whether the source exposes native change data capture.</summary>
        public bool SupportsChangeDataCapture { get; }

        /// <summary>Gets whether the source can emit explicit tombstones.</summary>
        public bool SupportsTombstones { get; }
    }

    /// <summary>Result of checking whether incremental extraction is supported.</summary>
    public sealed class IncrementalSupportReport
    {
        /// <summary>Creates a report.</summary>
        /// <param name="isSupported">True when incremental extraction is supported.</param>
        /// <param name="reasons">Reasons the source is unsupported; empty when supported.</param>
        public IncrementalSupportReport(bool isSupported, IReadOnlyList<string> reasons)
        {
            if (reasons == null)
            {
                throw new ArgumentNullException(nameof(reasons));
            }

            List<string> copy = new List<string>(reasons.Count);
            for (int i = 0; i < reasons.Count; i++)
            {
                string reason = reasons[i];
                if (reason == null)
                {
                    throw new ArgumentException("The support reasons contain a null entry.", nameof(reasons));
                }

                copy.Add(reason);
            }

            IsSupported = isSupported;
            Reasons = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>Gets whether incremental extraction is supported.</summary>
        public bool IsSupported { get; }

        /// <summary>Gets the unsupported reasons; empty when supported.</summary>
        public IReadOnlyList<string> Reasons { get; }
    }

    /// <summary>Checks incremental support against advertised capabilities.</summary>
    public static class IncrementalSupport
    {
        /// <summary>Builds a support report from capabilities.</summary>
        /// <param name="capabilities">Capabilities to check; null means no incremental contract.</param>
        /// <returns>The support report.</returns>
        public static IncrementalSupportReport Check(IncrementalSourceCapabilities? capabilities)
        {
            if (capabilities == null)
            {
                return new IncrementalSupportReport(false, new[] { "The source does not implement the incremental cursor contract." });
            }

            List<string> reasons = new List<string>();
            if (capabilities.CursorKind == IncrementalCursorKind.Unknown)
            {
                reasons.Add("The source does not declare a cursor policy.");
            }

            if (!capabilities.ImmutableKey)
            {
                reasons.Add("The source key is not immutable, so stable identity and version dedupe are unavailable.");
            }

            if (!capabilities.ConsistentUpperBound)
            {
                reasons.Add("The source cannot provide a consistent upper bound, so a complete window cannot be proven.");
            }

            return new IncrementalSupportReport(reasons.Count == 0, reasons);
        }
    }

    /// <summary>A source record with its cursor and an optional explicit tombstone flag.</summary>
    public sealed class IncrementalRecord
    {
        /// <summary>Creates a record.</summary>
        /// <param name="record">Stable source record.</param>
        /// <param name="cursor">Cursor of the record.</param>
        /// <param name="isTombstone">True when the source explicitly marks the record as deleted.</param>
        public IncrementalRecord(SourceRecord record, IncrementalCursor cursor, bool isTombstone = false)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            if (cursor == null)
            {
                throw new ArgumentNullException(nameof(cursor));
            }

            Record = record;
            Cursor = cursor;
            IsTombstone = isTombstone;
        }

        /// <summary>Gets the underlying stable record.</summary>
        public SourceRecord Record { get; }

        /// <summary>Gets the stable source id.</summary>
        public string SourceId => Record.SourceId;

        /// <summary>Gets the source payload.</summary>
        public JsonObject Data => Record.Data;

        /// <summary>Gets the cursor.</summary>
        public IncrementalCursor Cursor { get; }

        /// <summary>Gets whether the source explicitly marks this row as deleted.</summary>
        public bool IsTombstone { get; }

        /// <summary>Gets the canonical version text.</summary>
        public string Version => Cursor.Canonical;
    }

    /// <summary>A versioned incremental plan: a migration plan plus bounded overlap and retention policy.</summary>
    public sealed class IncrementalPlan
    {
        /// <summary>Creates a plan.</summary>
        /// <param name="migration">Base migration plan; applies the same mappings and target schema.</param>
        /// <param name="settings">Overlap, sequence overlap and retention policy.</param>
        public IncrementalPlan(MigrationPlan migration, IncrementalSettings settings)
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            Migration = migration;
            Settings = settings;
        }

        /// <summary>Gets the base migration plan.</summary>
        public MigrationPlan Migration { get; }

        /// <summary>Gets the incremental settings.</summary>
        public IncrementalSettings Settings { get; }

        /// <summary>Returns a stable hash for resume and revalidation.</summary>
        public string ComputePlanHash()
        {
            string material = Migration.ComputePlanHash() + "|" + Settings.Canonical;
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
        }
    }

    /// <summary>Bounded overlap and retention policy for incremental extraction.</summary>
    public sealed class IncrementalSettings
    {
        /// <summary>Creates settings.</summary>
        /// <param name="overlap">Time overlap re-read before the watermark for timestamp cursors.</param>
        /// <param name="sequenceOverlap">Sequence positions re-read before the watermark for sequence cursors.</param>
        /// <param name="retentionStart">Oldest cursor the source still retains.</param>
        /// <param name="requireReadBackVerification">True when a watermark may advance only after target read-back verification.</param>
        public IncrementalSettings(TimeSpan overlap, long sequenceOverlap, IncrementalCursor retentionStart, bool requireReadBackVerification)
        {
            if (overlap < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(overlap), "Overlap must not be negative.");
            }

            if (sequenceOverlap < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequenceOverlap), "Sequence overlap must not be negative.");
            }

            if (retentionStart == null)
            {
                throw new ArgumentNullException(nameof(retentionStart));
            }

            Overlap = overlap;
            SequenceOverlap = sequenceOverlap;
            RetentionStart = retentionStart;
            RequireReadBackVerification = requireReadBackVerification;
        }

        /// <summary>Gets the time overlap re-read before the watermark.</summary>
        public TimeSpan Overlap { get; }

        /// <summary>Gets the sequence positions re-read before the watermark.</summary>
        public long SequenceOverlap { get; }

        /// <summary>Gets the oldest cursor the source retains.</summary>
        public IncrementalCursor RetentionStart { get; }

        /// <summary>Gets whether watermarks require read-back verification.</summary>
        public bool RequireReadBackVerification { get; }

        /// <summary>Gets a stable policy text for plan hashing.</summary>
        public string Canonical
        {
            get
            {
                return Overlap.Ticks.ToString(CultureInfo.InvariantCulture) + "|" +
                    SequenceOverlap.ToString(CultureInfo.InvariantCulture) + "|" +
                    RetentionStart.Canonical + "|" +
                    (RequireReadBackVerification ? "1" : "0");
            }
        }
    }

    /// <summary>An approved historical backfill range. It never advances the live watermark.</summary>
    public sealed class IncrementalBackfillPlan
    {
        /// <summary>Creates a backfill plan.</summary>
        /// <param name="startExclusive">First excluded cursor.</param>
        /// <param name="endInclusive">Last included cursor.</param>
        /// <param name="partitionCount">Number of contiguous partitions; 1 through 10000.</param>
        /// <param name="approved">True when an operator approved this exact historical range.</param>
        public IncrementalBackfillPlan(IncrementalCursor startExclusive, IncrementalCursor endInclusive, int partitionCount, bool approved)
        {
            if (startExclusive == null)
            {
                throw new ArgumentNullException(nameof(startExclusive));
            }

            if (endInclusive == null)
            {
                throw new ArgumentNullException(nameof(endInclusive));
            }

            if (startExclusive.Kind != endInclusive.Kind)
            {
                throw new ArgumentException("The backfill bounds must use the same cursor policy.", nameof(endInclusive));
            }

            if (startExclusive.CompareTo(endInclusive) >= 0)
            {
                throw new ArgumentException("The backfill start must be before the end.", nameof(endInclusive));
            }

            if (partitionCount < 1 || partitionCount > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(partitionCount), "Partition count must be from 1 to 10000.");
            }

            StartExclusive = startExclusive;
            EndInclusive = endInclusive;
            PartitionCount = partitionCount;
            Approved = approved;
        }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor StartExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor EndInclusive { get; }

        /// <summary>Gets the number of contiguous partitions.</summary>
        public int PartitionCount { get; }

        /// <summary>Gets whether an operator approved the range.</summary>
        public bool Approved { get; }

        /// <summary>Returns a stable hash for resume and revalidation.</summary>
        public string ComputeBackfillHash()
        {
            string material = StartExclusive.Canonical + "|" + EndInclusive.Canonical + "|" +
                PartitionCount.ToString(CultureInfo.InvariantCulture) + "|" + (Approved ? "1" : "0");
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
        }
    }

    /// <summary>Options for one incremental or backfill run.</summary>
    public sealed class IncrementalRunOptions
    {
        /// <summary>Creates options.</summary>
        /// <param name="dryRun">True to perform zero target writes.</param>
        /// <param name="allowResume">True to load and save incremental checkpoints.</param>
        /// <param name="expectedSourceFingerprint">Expected source fingerprint; required for non-dry runs.</param>
        /// <param name="startCursor">First cursor to read when no checkpoint exists; null when resuming.</param>
        /// <param name="expectedPlanHash">Expected incremental plan hash; required for non-dry runs.</param>
        public IncrementalRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint, IncrementalCursor? startCursor, string? expectedPlanHash)
        {
            DryRun = dryRun;
            AllowResume = allowResume;
            ExpectedSourceFingerprint = expectedSourceFingerprint;
            StartCursor = startCursor;
            ExpectedPlanHash = expectedPlanHash;
        }

        /// <summary>Gets whether target writes are forbidden.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether checkpoint load/save is allowed.</summary>
        public bool AllowResume { get; }

        /// <summary>Gets the expected source fingerprint.</summary>
        public string? ExpectedSourceFingerprint { get; }

        /// <summary>Gets the first cursor for a run without a checkpoint, or null.</summary>
        public IncrementalCursor? StartCursor { get; }

        /// <summary>Gets the expected incremental plan hash.</summary>
        public string? ExpectedPlanHash { get; }
    }

    /// <summary>The outcome of one processed window.</summary>
    public sealed class IncrementalWindowResult
    {
        /// <summary>Creates a window result.</summary>
        /// <param name="lowerBoundExclusive">Window lower bound.</param>
        /// <param name="upperBoundInclusive">Window upper bound.</param>
        /// <param name="recordsRead">Records returned by the source.</param>
        /// <param name="written">Rows written.</param>
        /// <param name="skipped">Rows skipped by dedupe, version or dry run.</param>
        /// <param name="quarantined">Rows quarantined.</param>
        /// <param name="failed">Rows that failed.</param>
        /// <param name="unresolved">Rows with unknown write outcomes.</param>
        /// <param name="tombstones">Explicit tombstones reported but not deleted.</param>
        /// <param name="verified">True when every written row was read back.</param>
        /// <param name="advanced">True when the watermark advanced past the lower bound.</param>
        public IncrementalWindowResult(IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive, int recordsRead, int written, int skipped, int quarantined, int failed, int unresolved, int tombstones, bool verified, bool advanced)
        {
            if (recordsRead < 0 || written < 0 || skipped < 0 || quarantined < 0 || failed < 0 || unresolved < 0 || tombstones < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recordsRead), "Counts must not be negative.");
            }

            if (written + skipped + quarantined + failed + unresolved + tombstones != recordsRead)
            {
                throw new ArgumentException("Window counts must account for every record exactly once.");
            }

            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
            RecordsRead = recordsRead;
            Written = written;
            Skipped = skipped;
            Quarantined = quarantined;
            Failed = failed;
            Unresolved = unresolved;
            Tombstones = tombstones;
            Verified = verified;
            Advanced = advanced;
        }

        /// <summary>Gets the window lower bound.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the window upper bound.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets whether every written row was read back.</summary>
        public bool Verified { get; }

        /// <summary>Gets whether the watermark advanced past the lower bound.</summary>
        public bool Advanced { get; }
    }

    /// <summary>Machine-readable summary of an incremental run.</summary>
    public sealed class IncrementalRunSummary
    {
        /// <summary>Creates a summary.</summary>
        /// <param name="spec">Summary values.</param>
        public IncrementalRunSummary(IncrementalRunSummarySpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanName))
            {
                throw new ArgumentException("The plan name must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanHash))
            {
                throw new ArgumentException("The plan hash must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.SourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(spec));
            }

            if (spec.Windows == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            int accounted = spec.Written + spec.Skipped + spec.Quarantined + spec.Failed + spec.Unresolved + spec.Tombstones;
            if (accounted != spec.RecordsRead)
            {
                throw new ArgumentException("Incremental summary counts must account for every record exactly once.");
            }

            int windowRecords = 0;
            for (int i = 0; i < spec.Windows.Count; i++)
            {
                IncrementalWindowResult window = spec.Windows[i];
                if (window == null)
                {
                    throw new ArgumentException("The window results contain a null entry.", nameof(spec));
                }

                windowRecords += window.RecordsRead;
            }

            if (windowRecords != spec.RecordsRead)
            {
                throw new ArgumentException("Window records must sum to the total records read.");
            }

            PlanHash = spec.PlanHash;
            PlanName = spec.PlanName;
            SourceFingerprint = spec.SourceFingerprint;
            WatermarkBefore = spec.WatermarkBefore;
            WatermarkAfter = spec.WatermarkAfter;
            Resumed = spec.Resumed;
            DryRun = spec.DryRun;
            Completed = spec.Completed;
            VerificationSucceeded = spec.VerificationSucceeded;
            CheckpointSaved = spec.CheckpointSaved;
            ChangeDataCaptureMode = IncrementalChangeDataCaptureMode.PollingOnly;
            ClaimsCompleteCdc = false;
            RecordsRead = spec.RecordsRead;
            Written = spec.Written;
            Skipped = spec.Skipped;
            Quarantined = spec.Quarantined;
            Failed = spec.Failed;
            Unresolved = spec.Unresolved;
            Tombstones = spec.Tombstones;
            WindowsProcessed = spec.Windows.Count;
            BlockingReason = spec.BlockingReason;
            Rows = spec.Rows;
            TombstoneRows = spec.TombstoneRows;
            Windows = spec.Windows;
        }

        /// <summary>Gets the plan name.</summary>
        public string PlanName { get; }

        /// <summary>Gets the incremental plan hash.</summary>
        public string PlanHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the watermark before the run, or null when there was none.</summary>
        public IncrementalCursor? WatermarkBefore { get; }

        /// <summary>Gets the watermark after the run, equal to the before value when it did not advance.</summary>
        public IncrementalCursor? WatermarkAfter { get; }

        /// <summary>Gets whether the run resumed from a checkpoint.</summary>
        public bool Resumed { get; }

        /// <summary>Gets whether the run was a dry run.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether the live watermark advanced and the window was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets whether target read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; }

        /// <summary>Gets whether the checkpoint was saved after this run.</summary>
        public bool CheckpointSaved { get; }

        /// <summary>Gets the capture mode; polling runs always report PollingOnly.</summary>
        public IncrementalChangeDataCaptureMode ChangeDataCaptureMode { get; }

        /// <summary>Gets whether this run claims complete change data capture; always false for polling.</summary>
        public bool ClaimsCompleteCdc { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets the number of windows processed.</summary>
        public int WindowsProcessed { get; }

        /// <summary>Gets why the run did not advance, or null when it completed.</summary>
        public string? BlockingReason { get; }

        /// <summary>Gets per-row outcomes for the run.</summary>
        public IReadOnlyList<RowResult> Rows { get; }

        /// <summary>Gets explicit tombstones reported by this run; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; }

        /// <summary>Gets per-window accounting.</summary>
        public IReadOnlyList<IncrementalWindowResult> Windows { get; }
    }

    /// <summary>Input for <see cref="IncrementalRunSummary"/>.</summary>
    public sealed class IncrementalRunSummarySpec
    {
        /// <summary>Gets or sets blocking reason.</summary>
        public string? BlockingReason { get; set; }

        /// <summary>Gets or sets whether the run resumed from a checkpoint.</summary>
        public bool Resumed { get; set; }

        /// <summary>Gets or sets dry run.</summary>
        public bool DryRun { get; set; }

        /// <summary>Gets or sets whether the run completed.</summary>
        public bool Completed { get; set; }

        /// <summary>Gets or sets failed rows.</summary>
        public int Failed { get; set; }

        /// <summary>Gets or sets the plan hash.</summary>
        public string PlanHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the plan name.</summary>
        public string PlanName { get; set; } = string.Empty;

        /// <summary>Gets or sets quarantined rows.</summary>
        public int Quarantined { get; set; }

        /// <summary>Gets or sets read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; set; }

        /// <summary>Gets or sets whether the checkpoint was saved.</summary>
        public bool CheckpointSaved { get; set; }

        /// <summary>Gets or sets the source fingerprint.</summary>
        public string SourceFingerprint { get; set; } = string.Empty;

        /// <summary>Gets or sets skipped rows.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets tombstones.</summary>
        public int Tombstones { get; set; }

        /// <summary>Gets or sets unresolved rows.</summary>
        public int Unresolved { get; set; }

        /// <summary>Gets or sets written rows.</summary>
        public int Written { get; set; }

        /// <summary>Gets or sets the watermark before the run.</summary>
        public IncrementalCursor? WatermarkBefore { get; set; }

        /// <summary>Gets or sets the watermark after the run.</summary>
        public IncrementalCursor? WatermarkAfter { get; set; }

        /// <summary>Gets or sets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets reported tombstones; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets per-window results.</summary>
        public IReadOnlyList<IncrementalWindowResult> Windows { get; set; } = Array.Empty<IncrementalWindowResult>();

        /// <summary>Gets or sets records read.</summary>
        public int RecordsRead { get; set; }
    }

    /// <summary>A persisted incremental checkpoint: watermark and applied versions.</summary>
    public sealed class IncrementalCheckpoint
    {
        /// <summary>Creates a checkpoint.</summary>
        /// <param name="planHash">Incremental plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="watermark">High-water mark of the last fully verified window.</param>
        /// <param name="appliedVersions">Applied source id to canonical version text.</param>
        public IncrementalCheckpoint(string planHash, string sourceFingerprint, IncrementalCursor watermark, IReadOnlyDictionary<string, string> appliedVersions)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be empty.", nameof(planHash));
            }

            if (string.IsNullOrWhiteSpace(sourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint));
            }

            if (watermark == null)
            {
                throw new ArgumentNullException(nameof(watermark));
            }

            if (appliedVersions == null)
            {
                throw new ArgumentNullException(nameof(appliedVersions));
            }

            Dictionary<string, string> copy = new Dictionary<string, string>(appliedVersions.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in appliedVersions)
            {
                if (entry.Key == null)
                {
                    throw new ArgumentException("The applied versions contain a null source id.", nameof(appliedVersions));
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The applied version for '" + entry.Key + "' must not be empty.", nameof(appliedVersions));
                }

                IncrementalCursor.Parse(entry.Value);
                copy[entry.Key] = entry.Value;
            }

            PlanHash = planHash;
            SourceFingerprint = sourceFingerprint;
            Watermark = watermark;
            AppliedVersions = new ReadOnlyDictionary<string, string>(copy);
        }

        /// <summary>Gets the incremental plan hash.</summary>
        public string PlanHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the high-water mark of the last fully verified window.</summary>
        public IncrementalCursor Watermark { get; }

        /// <summary>Gets applied source ids to canonical version text.</summary>
        public IReadOnlyDictionary<string, string> AppliedVersions { get; }

        /// <summary>Gets the applied cursor for a source id, or null when it was not applied.</summary>
        /// <param name="sourceId">Stable source id.</param>
        /// <returns>The applied cursor, or null.</returns>
        public IncrementalCursor? GetAppliedCursor(string sourceId)
        {
            if (sourceId == null)
            {
                throw new ArgumentNullException(nameof(sourceId));
            }

            string? canonical;
            if (!AppliedVersions.TryGetValue(sourceId, out canonical))
            {
                return null;
            }

            return IncrementalCursor.Parse(canonical);
        }
    }

    /// <summary>A persisted backfill checkpoint. It never carries the live watermark.</summary>
    public sealed class IncrementalBackfillCheckpoint
    {
        /// <summary>Creates a checkpoint.</summary>
        /// <param name="backfillHash">Backfill plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="lastCompletedPartitionEnd">End cursor of the last fully verified partition.</param>
        /// <param name="appliedVersions">Applied source id to canonical version text.</param>
        /// <param name="completed">True when the whole range was verified.</param>
        /// <param name="completedPartitions">Partitions that were fully verified, in order.</param>
        public IncrementalBackfillCheckpoint(string backfillHash, string sourceFingerprint, IncrementalCursor lastCompletedPartitionEnd, IReadOnlyDictionary<string, string> appliedVersions, bool completed, IReadOnlyList<IncrementalBackfillPartitionResult> completedPartitions)
        {
            if (string.IsNullOrWhiteSpace(backfillHash))
            {
                throw new ArgumentException("The backfill hash must not be empty.", nameof(backfillHash));
            }

            if (string.IsNullOrWhiteSpace(sourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint));
            }

            if (lastCompletedPartitionEnd == null)
            {
                throw new ArgumentNullException(nameof(lastCompletedPartitionEnd));
            }

            if (appliedVersions == null)
            {
                throw new ArgumentNullException(nameof(appliedVersions));
            }

            if (completedPartitions == null)
            {
                throw new ArgumentNullException(nameof(completedPartitions));
            }

            Dictionary<string, string> versionCopy = CopyAppliedVersions(appliedVersions);
            List<IncrementalBackfillPartitionResult> partitionCopy = CopyPartitions(completedPartitions);

            BackfillHash = backfillHash;
            SourceFingerprint = sourceFingerprint;
            LastCompletedPartitionEnd = lastCompletedPartitionEnd;
            AppliedVersions = new ReadOnlyDictionary<string, string>(versionCopy);
            Completed = completed;
            CompletedPartitions = new ReadOnlyCollection<IncrementalBackfillPartitionResult>(partitionCopy);
        }

        /// <summary>Gets the backfill plan hash.</summary>
        public string BackfillHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the end cursor of the last fully verified partition.</summary>
        public IncrementalCursor LastCompletedPartitionEnd { get; }

        /// <summary>Gets applied source ids to canonical version text.</summary>
        public IReadOnlyDictionary<string, string> AppliedVersions { get; }

        /// <summary>Gets whether the whole backfill range was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets partitions that were fully verified, in order.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> CompletedPartitions { get; }

        /// <summary>Gets the applied cursor for a source id, or null when it was not applied.</summary>
        /// <param name="sourceId">Stable source id.</param>
        /// <returns>The applied cursor, or null.</returns>
        public IncrementalCursor? GetAppliedCursor(string sourceId)
        {
            if (sourceId == null)
            {
                throw new ArgumentNullException(nameof(sourceId));
            }

            string? canonical;
            if (!AppliedVersions.TryGetValue(sourceId, out canonical))
            {
                return null;
            }

            return IncrementalCursor.Parse(canonical);
        }

        /// <summary>Copies and validates applied versions.</summary>
        private static Dictionary<string, string> CopyAppliedVersions(IReadOnlyDictionary<string, string> appliedVersions)
        {
            if (appliedVersions == null)
            {
                throw new ArgumentNullException(nameof(appliedVersions));
            }

            Dictionary<string, string> copy = new Dictionary<string, string>(appliedVersions.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in appliedVersions)
            {
                if (entry.Key == null)
                {
                    throw new ArgumentException("The applied versions contain a null source id.", nameof(appliedVersions));
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The applied version for '" + entry.Key + "' must not be empty.", nameof(appliedVersions));
                }

                IncrementalCursor.Parse(entry.Value);
                copy[entry.Key] = entry.Value;
            }

            return copy;
        }

        /// <summary>Copies and validates completed partitions.</summary>
        private static List<IncrementalBackfillPartitionResult> CopyPartitions(IReadOnlyList<IncrementalBackfillPartitionResult> completedPartitions)
        {
            if (completedPartitions == null)
            {
                throw new ArgumentNullException(nameof(completedPartitions));
            }

            List<IncrementalBackfillPartitionResult> copy = new List<IncrementalBackfillPartitionResult>(completedPartitions.Count);
            for (int i = 0; i < completedPartitions.Count; i++)
            {
                if (completedPartitions[i] == null)
                {
                    throw new ArgumentException("The completed partitions contain a null entry.", nameof(completedPartitions));
                }

                copy.Add(completedPartitions[i]);
            }

            return copy;
        }
    }

    /// <summary>The outcome of one backfill partition.</summary>
    public sealed class IncrementalBackfillPartitionResult
    {
        /// <summary>Creates a partition result.</summary>
        /// <param name="partitionIndex">Zero-based partition index.</param>
        /// <param name="lowerBoundExclusive">Partition lower bound.</param>
        /// <param name="upperBoundInclusive">Partition upper bound.</param>
        /// <param name="recordsRead">Records returned by the source.</param>
        /// <param name="written">Rows written.</param>
        /// <param name="skipped">Rows skipped by dedupe, version or dry run.</param>
        /// <param name="quarantined">Rows quarantined.</param>
        /// <param name="failed">Rows that failed.</param>
        /// <param name="unresolved">Rows with unknown write outcomes.</param>
        /// <param name="tombstones">Explicit tombstones reported but not deleted.</param>
        /// <param name="verified">True when every written row was read back.</param>
        /// <param name="checkpointAdvanced">True when the partition was checkpointed.</param>
        public IncrementalBackfillPartitionResult(int partitionIndex, IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive, int recordsRead, int written, int skipped, int quarantined, int failed, int unresolved, int tombstones, bool verified, bool checkpointAdvanced)
        {
            if (recordsRead < 0 || written < 0 || skipped < 0 || quarantined < 0 || failed < 0 || unresolved < 0 || tombstones < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recordsRead), "Counts must not be negative.");
            }

            if (written + skipped + quarantined + failed + unresolved + tombstones != recordsRead)
            {
                throw new ArgumentException("Partition counts must account for every record exactly once.");
            }

            PartitionIndex = partitionIndex;
            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
            RecordsRead = recordsRead;
            Written = written;
            Skipped = skipped;
            Quarantined = quarantined;
            Failed = failed;
            Unresolved = unresolved;
            Tombstones = tombstones;
            Verified = verified;
            CheckpointAdvanced = checkpointAdvanced;
        }

        /// <summary>Gets the zero-based partition index.</summary>
        public int PartitionIndex { get; }

        /// <summary>Gets the partition lower bound.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the partition upper bound.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets whether every written row was read back.</summary>
        public bool Verified { get; }

        /// <summary>Gets whether the partition was checkpointed.</summary>
        public bool CheckpointAdvanced { get; }
    }

    /// <summary>Machine-readable summary of an approved historical backfill. It never advances the live watermark.</summary>
    public sealed class IncrementalBackfillSummary
    {
        /// <summary>Creates a summary.</summary>
        /// <param name="spec">Summary values.</param>
        public IncrementalBackfillSummary(IncrementalBackfillSummarySpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanName))
            {
                throw new ArgumentException("The plan name must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.BackfillHash))
            {
                throw new ArgumentException("The backfill hash must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.SourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(spec));
            }

            if (spec.Partitions == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            int accounted = spec.Written + spec.Skipped + spec.Quarantined + spec.Failed + spec.Unresolved + spec.Tombstones;
            if (accounted != spec.RecordsRead)
            {
                throw new ArgumentException("Backfill summary counts must account for every record exactly once.");
            }

            ValidatePartitionsSum(spec.Partitions, spec.RecordsRead, spec.Written);

            PlanName = spec.PlanName;
            BackfillHash = spec.BackfillHash;
            SourceFingerprint = spec.SourceFingerprint;
            StartExclusive = spec.StartExclusive;
            EndInclusive = spec.EndInclusive;
            PartitionsTotal = spec.Partitions.Count;
            PartitionsCompleted = spec.PartitionsCompleted;
            PartitionsFailed = spec.PartitionsFailed;
            RecordsRead = spec.RecordsRead;
            Written = spec.Written;
            Skipped = spec.Skipped;
            Quarantined = spec.Quarantined;
            Failed = spec.Failed;
            Unresolved = spec.Unresolved;
            Tombstones = spec.Tombstones;
            Completed = spec.Completed;
            Canceled = spec.Canceled;
            DryRun = spec.DryRun;
            VerificationSucceeded = spec.VerificationSucceeded;
            CheckpointSaved = spec.CheckpointSaved;
            LiveWatermarkBefore = spec.LiveWatermarkBefore;
            LiveWatermarkAfter = spec.LiveWatermarkAfter;
            BlockingReason = spec.BlockingReason;
            Rows = spec.Rows;
            TombstoneRows = spec.TombstoneRows;
            Partitions = spec.Partitions;
        }

        /// <summary>Validates that partition counts sum to the summary totals.</summary>
        private static void ValidatePartitionsSum(IReadOnlyList<IncrementalBackfillPartitionResult> partitions, int recordsRead, int written)
        {
            if (partitions == null)
            {
                throw new ArgumentNullException(nameof(partitions));
            }

            int partitionRecords = 0;
            int partitionWritten = 0;
            for (int i = 0; i < partitions.Count; i++)
            {
                IncrementalBackfillPartitionResult partition = partitions[i];
                if (partition == null)
                {
                    throw new ArgumentException("The partition results contain a null entry.", nameof(partitions));
                }

                partitionRecords += partition.RecordsRead;
                partitionWritten += partition.Written;
            }

            if (partitionRecords != recordsRead || partitionWritten != written)
            {
                throw new ArgumentException("Partition results must sum to the summary totals.");
            }
        }

        /// <summary>Gets the plan name.</summary>
        public string PlanName { get; }

        /// <summary>Gets the backfill plan hash.</summary>
        public string BackfillHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor StartExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor EndInclusive { get; }

        /// <summary>Gets the number of partitions.</summary>
        public int PartitionsTotal { get; }

        /// <summary>Gets the number of fully verified partitions.</summary>
        public int PartitionsCompleted { get; }

        /// <summary>Gets the number of partitions that blocked completion.</summary>
        public int PartitionsFailed { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets whether the whole approved range was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets whether the run was canceled.</summary>
        public bool Canceled { get; }

        /// <summary>Gets whether the run was a dry run.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether target read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; }

        /// <summary>Gets whether the backfill checkpoint was saved.</summary>
        public bool CheckpointSaved { get; }

        /// <summary>Gets the live watermark before the backfill, or null.</summary>
        public IncrementalCursor? LiveWatermarkBefore { get; }

        /// <summary>Gets the live watermark after the backfill; it must equal the before value.</summary>
        public IncrementalCursor? LiveWatermarkAfter { get; }

        /// <summary>Gets why the backfill did not complete, or null when it did.</summary>
        public string? BlockingReason { get; }

        /// <summary>Gets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; }

        /// <summary>Gets reported tombstones; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; }

        /// <summary>Gets per-partition accounting.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> Partitions { get; }
    }

    /// <summary>Input for <see cref="IncrementalBackfillSummary"/>.</summary>
    public sealed class IncrementalBackfillSummarySpec
    {
        /// <summary>Gets or sets blocking reason.</summary>
        public string? BlockingReason { get; set; }

        /// <summary>Gets or sets whether the run was canceled.</summary>
        public bool Canceled { get; set; }

        /// <summary>Gets or sets whether the run was a dry run.</summary>
        public bool DryRun { get; set; }

        /// <summary>Gets or sets whether the whole range completed.</summary>
        public bool Completed { get; set; }

        /// <summary>Gets or sets failed rows.</summary>
        public int Failed { get; set; }

        /// <summary>Gets or sets the backfill hash.</summary>
        public string BackfillHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the end cursor.</summary>
        public IncrementalCursor EndInclusive { get; set; } = null!;

        /// <summary>Gets or sets the number of failed partitions.</summary>
        public int PartitionsFailed { get; set; }

        /// <summary>Gets or sets the number of partitions.</summary>
        public int PartitionsTotal { get; set; }

        /// <summary>Gets or sets the number of completed partitions.</summary>
        public int PartitionsCompleted { get; set; }

        /// <summary>Gets or sets the plan name.</summary>
        public string PlanName { get; set; } = string.Empty;

        /// <summary>Gets or sets quarantined rows.</summary>
        public int Quarantined { get; set; }

        /// <summary>Gets or sets read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; set; }

        /// <summary>Gets or sets the source fingerprint.</summary>
        public string SourceFingerprint { get; set; } = string.Empty;

        /// <summary>Gets or sets skipped rows.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets the start cursor.</summary>
        public IncrementalCursor StartExclusive { get; set; } = null!;

        /// <summary>Gets or sets tombstones.</summary>
        public int Tombstones { get; set; }

        /// <summary>Gets or sets unresolved rows.</summary>
        public int Unresolved { get; set; }

        /// <summary>Gets or sets written rows.</summary>
        public int Written { get; set; }

        /// <summary>Gets or sets records read.</summary>
        public int RecordsRead { get; set; }

        /// <summary>Gets or sets whether the checkpoint was saved.</summary>
        public bool CheckpointSaved { get; set; }

        /// <summary>Gets or sets the live watermark before the backfill.</summary>
        public IncrementalCursor? LiveWatermarkBefore { get; set; }

        /// <summary>Gets or sets the live watermark after the backfill.</summary>
        public IncrementalCursor? LiveWatermarkAfter { get; set; }

        /// <summary>Gets or sets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets reported tombstones.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets per-partition results.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> Partitions { get; set; } = Array.Empty<IncrementalBackfillPartitionResult>();
    }

    /// <summary>Thrown when the source cannot support safe incremental extraction.</summary>
    public sealed class IncrementalUnsupportedException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="report">Support report with the reasons.</param>
        public IncrementalUnsupportedException(IncrementalSupportReport report) : base(BuildMessage(report))
        {
            Report = report ?? throw new ArgumentNullException(nameof(report));
        }

        /// <summary>Gets the support report.</summary>
        public IncrementalSupportReport Report { get; }

        private static string BuildMessage(IncrementalSupportReport report)
        {
            return "Incremental extraction is unsupported: " + string.Join("; ", report.Reasons);
        }
    }

    /// <summary>Thrown when a source would read before its retained retention boundary.</summary>
    public sealed class IncrementalRetentionExpiredException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalRetentionExpiredException(string message) : base(message)
        {
        }
    }

    /// <summary>Thrown when a source returns records out of cursor order or with an unstable version.</summary>
    public sealed class IncrementalCursorUnstableException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalCursorUnstableException(string message) : base(message)
        {
        }
    }

    /// <summary>Thrown when a source returns a record outside the requested window.</summary>
    public sealed class IncrementalWindowViolationException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalWindowViolationException(string message) : base(message)
        {
        }
    }

    /// <summary>Thrown when the target cannot provide the verification needed to advance a watermark.</summary>
    public sealed class IncrementalVerificationUnsupportedException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalVerificationUnsupportedException(string message) : base(message)
        {
        }
    }

    /// <summary>Thrown when a backfill plan was not approved.</summary>
    public sealed class IncrementalBackfillNotApprovedException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalBackfillNotApprovedException(string message) : base(message)
        {
        }
    }
}