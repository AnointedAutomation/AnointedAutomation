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

}
