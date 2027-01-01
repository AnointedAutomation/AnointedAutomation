// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Diffing;
using AnointedAutomation.Logging;
using DiffChangeKind = AnointedAutomation.Diffing.ChangeKind;

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// Tracks changes to an object against a detached baseline JSON snapshot and records ordered change sets at each
    /// checkpoint.
    /// </summary>
    /// <typeparam name="T">The reference type of the tracked target.</typeparam>
    public sealed class ChangeTracker<T> where T : class
    {
        private const int SnapshotMaxDepth = 64;

        private readonly JsonNode _baseline;
        private readonly List<ChangeSet> _history = new List<ChangeSet>();
        private readonly IReadOnlyList<ChangeSet> _historyView;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly T _target;
        private readonly TimeProvider _timeProvider;

        private long _sequence;
        private JsonNode _lastCheckpoint;

        /// <summary>
        /// Creates the tracker and captures the baseline snapshot at once.
        /// </summary>
        /// <param name="target">The object to track.</param>
        /// <param name="options">The tracking options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="options"/> is null.</exception>
        /// <exception cref="UnsupportedSnapshotException">The target has a cycle, exceeds the depth limit or holds a type that JSON cannot serialize.</exception>
        public ChangeTracker(T target, ChangeTrackingOptions options)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _target = target;
            _serializerOptions = new JsonSerializerOptions(options.SerializerOptions);
            _serializerOptions.MaxDepth = SnapshotMaxDepth;
            _serializerOptions.ReferenceHandler = null;
            _timeProvider = options.TimeProvider;
            _historyView = _history.AsReadOnly();
            _baseline = TakeSnapshot();
            _lastCheckpoint = _baseline;
        }

        /// <summary>Gets the recorded change sets in checkpoint order.</summary>
        public IReadOnlyList<ChangeSet> History
        {
            get
            {
                return _historyView;
            }
        }

        /// <summary>
        /// Diffs the previous checkpoint snapshot (initially the baseline) against the target now, appends a change set
        /// with the next sequence number and the clock time, and returns it. An empty set is still recorded.
        /// </summary>
        /// <returns>The recorded change set.</returns>
        /// <exception cref="UnsupportedSnapshotException">The target has a cycle, exceeds the depth limit or holds a type that JSON cannot serialize.</exception>
        public ChangeSet Checkpoint()
        {
            JsonNode current = TakeSnapshot();
            List<ChangeEntry> changes = Compare(_lastCheckpoint, current);
            _sequence++;
            ChangeSet set = new ChangeSet(_sequence, _timeProvider.GetUtcNow(), changes);
            _history.Add(set);
            _lastCheckpoint = current;
            return set;
        }

        /// <summary>
        /// Diffs the baseline snapshot against the target now without recording a change set.
        /// </summary>
        /// <returns>The changes since the baseline in path order.</returns>
        /// <exception cref="UnsupportedSnapshotException">The target has a cycle, exceeds the depth limit or holds a type that JSON cannot serialize.</exception>
        public IReadOnlyList<ChangeEntry> GetChangesSinceBaseline()
        {
            JsonNode current = TakeSnapshot();
            return Compare(_baseline, current);
        }

        private static List<ChangeEntry> Compare(JsonNode before, JsonNode after)
        {
            JsonDiffOptions diffOptions = new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal));
            IReadOnlyList<JsonChange> diffChanges = JsonDiffer.Diff(before, after, diffOptions);
            List<ChangeEntry> entries = new List<ChangeEntry>(diffChanges.Count);
            for (int i = 0; i < diffChanges.Count; i++)
            {
                entries.Add(MapChange(diffChanges[i]));
            }

            return entries;
        }

        private static JsonNode? Detach(JsonNode? value)
        {
            if (value == null)
            {
                return null;
            }

            return value.DeepClone();
        }

        private static ChangeEntry MapChange(JsonChange change)
        {
            DiffChangeKind kind = change.Kind;
            if (kind == DiffChangeKind.Added)
            {
                return new ChangeEntry(change.Path, ChangeKind.Added, null, Detach(change.After));
            }

            if (kind == DiffChangeKind.Removed)
            {
                return new ChangeEntry(change.Path, ChangeKind.Removed, Detach(change.Before), null);
            }

            if (kind == DiffChangeKind.Changed)
            {
                return new ChangeEntry(change.Path, ChangeKind.Updated, Detach(change.Before), Detach(change.After));
            }

            throw new InvalidOperationException("The diff returned the unsupported change kind " + kind + ".");
        }

        private JsonNode TakeSnapshot()
        {
            string? typeName = typeof(T).FullName;
            try
            {
                JsonNode? snapshot = JsonSerializer.SerializeToNode(_target, _serializerOptions);
                if (snapshot == null)
                {
                    throw new InvalidOperationException(
                        "The change tracking snapshot of type '" + typeName + "' is null.");
                }

                return snapshot;
            }
            catch (JsonException ex)
            {
                LogMessage.Error("Change tracking snapshot failed", ex, ("type", typeName));
                throw new UnsupportedSnapshotException(
                    "The change tracking snapshot of type '" + typeName + "' failed: " + ex.Message,
                    ex);
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Error("Change tracking snapshot failed", ex, ("type", typeName));
                throw new UnsupportedSnapshotException(
                    "The change tracking snapshot of type '" + typeName + "' is not supported: " + ex.Message,
                    ex);
            }
        }
    }
}
