// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.ChangeTracking;
using Xunit;

namespace AnointedAutomation.ChangeTracking.Tests
{
    /// <summary>
    /// Proves the tracker captures a detached baseline, records scalar, nested and array changes with RFC 6901 paths and
    /// detached values, numbers checkpoints in order, stamps them with the injected clock, and rejects cycles,
    /// unsupported types and null inputs.
    /// </summary>
    public sealed class ChangeTrackerTests
    {
        private static readonly DateTimeOffset BaseTime = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

        /// <summary>
        /// Proves array mutations are recorded at positional JSON Pointer paths: an appended line is Added and a removed
        /// line is Removed.
        /// </summary>
        [Fact]
        public void Array_AddAndRemove_Recorded()
        {
            Order order = NewOrder();
            order.Lines.Add(new Line { Sku = "a", Qty = 1 });
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Lines.Add(new Line { Sku = "b", Qty = 2 });
            ChangeSet added = tracker.Checkpoint();
            ChangeEntry addedEntry = Assert.Single(added.Changes);
            Assert.Equal("/Lines/1", addedEntry.Path);
            Assert.Equal(ChangeKind.Added, addedEntry.Kind);
            Assert.Null(addedEntry.OldValue);
            Assert.NotNull(addedEntry.NewValue);

            order.Lines.RemoveAt(1);
            ChangeSet removed = tracker.Checkpoint();
            ChangeEntry removedEntry = Assert.Single(removed.Changes);
            Assert.Equal("/Lines/1", removedEntry.Path);
            Assert.Equal(ChangeKind.Removed, removedEntry.Kind);
            Assert.NotNull(removedEntry.OldValue);
            Assert.Null(removedEntry.NewValue);
        }

        /// <summary>
        /// Proves each change set is stamped with the injected TimeProvider time, not the system clock.
        /// </summary>
        [Fact]
        public void CapturedAt_UsesTimeProvider()
        {
            ManualTimeProvider clock = new ManualTimeProvider(BaseTime);
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order, clock);

            clock.Advance(TimeSpan.FromMinutes(5));
            ChangeSet first = tracker.Checkpoint();

            clock.Advance(TimeSpan.FromMinutes(7));
            ChangeSet second = tracker.Checkpoint();

            Assert.Equal(BaseTime.AddMinutes(5), first.CapturedAt);
            Assert.Equal(BaseTime.AddMinutes(12), second.CapturedAt);
        }

        /// <summary>
        /// Proves successive checkpoints take sequences 1, 2 and 3 and each set holds only the changes since the
        /// previous checkpoint.
        /// </summary>
        [Fact]
        public void Checkpoints_SuccessiveSequences()
        {
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Total = 11m;
            ChangeSet first = tracker.Checkpoint();
            order.Total = 12m;
            ChangeSet second = tracker.Checkpoint();
            order.Total = 13m;
            ChangeSet third = tracker.Checkpoint();

            Assert.Equal(1L, first.Sequence);
            Assert.Equal(2L, second.Sequence);
            Assert.Equal(3L, third.Sequence);
            Assert.Equal(11m, Assert.Single(first.Changes).NewValue!.GetValue<decimal>());
            Assert.Equal(11m, Assert.Single(second.Changes).OldValue!.GetValue<decimal>());
            Assert.Equal(12m, Assert.Single(second.Changes).NewValue!.GetValue<decimal>());
            Assert.Equal(12m, Assert.Single(third.Changes).OldValue!.GetValue<decimal>());
            Assert.Equal(13m, Assert.Single(third.Changes).NewValue!.GetValue<decimal>());
            Assert.Equal(3, tracker.History.Count);
        }

        /// <summary>
        /// Proves a tracker rejects null options at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullOptions_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                delegate { new ChangeTracker<Order>(NewOrder(), null!); });

            Assert.Equal("options", exception.ParamName);
        }

        /// <summary>
        /// Proves a tracker rejects a null target at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullTarget_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                delegate { new ChangeTracker<Order>(null!, NewOptions()); });

            Assert.Equal("target", exception.ParamName);
        }

        /// <summary>
        /// Proves a self-referencing object is rejected with UnsupportedSnapshotException and the JsonException as inner.
        /// </summary>
        [Fact]
        public void Cycle_ThrowsUnsupportedSnapshot()
        {
            CyclicNode node = new CyclicNode();
            node.Next = node;

            UnsupportedSnapshotException exception = Assert.Throws<UnsupportedSnapshotException>(
                delegate { new ChangeTracker<CyclicNode>(node, NewOptions()); });

            Assert.NotNull(exception.InnerException);
            Assert.Equal(typeof(JsonException), exception.InnerException.GetType());
        }

        /// <summary>
        /// Proves options reject null inputs, a change set rejects a sequence below one and a change entry rejects a
        /// null path or an unset kind.
        /// </summary>
        [Fact]
        public void InvalidInput_Throws()
        {
            Assert.Equal(
                "serializerOptions",
                Assert.Throws<ArgumentNullException>(
                    delegate { new ChangeTrackingOptions(null!, new Dictionary<string, string>(), new ManualTimeProvider(BaseTime)); }).ParamName);
            Assert.Equal(
                "collectionKeys",
                Assert.Throws<ArgumentNullException>(
                    delegate { new ChangeTrackingOptions(new JsonSerializerOptions(), null!, new ManualTimeProvider(BaseTime)); }).ParamName);
            Assert.Equal(
                "timeProvider",
                Assert.Throws<ArgumentNullException>(
                    delegate { new ChangeTrackingOptions(new JsonSerializerOptions(), new Dictionary<string, string>(), null!); }).ParamName);
            Assert.Throws<ArgumentOutOfRangeException>(
                delegate { new ChangeSet(0, BaseTime, new List<ChangeEntry>()); });
            Assert.Equal(
                "path",
                Assert.Throws<ArgumentNullException>(
                    delegate { new ChangeEntry(null!, ChangeKind.Added, null, null); }).ParamName);
            Assert.Throws<ArgumentException>(
                delegate { new ChangeEntry("/Total", ChangeKind.Unknown, null, null); });
        }

        /// <summary>
        /// Proves a nested object update is recorded at the nested JSON Pointer /Ship/City.
        /// </summary>
        [Fact]
        public void Nested_Update_Recorded()
        {
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Ship.City = "B";
            ChangeSet set = tracker.Checkpoint();

            ChangeEntry entry = Assert.Single(set.Changes);
            Assert.Equal("/Ship/City", entry.Path);
            Assert.Equal(ChangeKind.Updated, entry.Kind);
            Assert.Equal("A", entry.OldValue!.GetValue<string>());
            Assert.Equal("B", entry.NewValue!.GetValue<string>());
        }

        /// <summary>
        /// Proves reverting a change to the baseline value reports no changes since the baseline.
        /// </summary>
        [Fact]
        public void RevertToBaseline_NoChangesSinceBaseline()
        {
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Total = 15m;
            order.Total = 10m;

            Assert.Empty(tracker.GetChangesSinceBaseline());
            Assert.Empty(tracker.History);
        }

        /// <summary>
        /// Proves a scalar update is recorded as one Updated change at /Total with the old value 10 and the new value 12.
        /// </summary>
        [Fact]
        public void Scalar_Update_Recorded()
        {
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Total = 12m;
            ChangeSet set = tracker.Checkpoint();

            ChangeEntry entry = Assert.Single(set.Changes);
            Assert.Equal("/Total", entry.Path);
            Assert.Equal(ChangeKind.Updated, entry.Kind);
            Assert.Equal(10m, entry.OldValue!.GetValue<decimal>());
            Assert.Equal(12m, entry.NewValue!.GetValue<decimal>());
        }

        /// <summary>
        /// Proves the recorded old and new values are detached clones: later edits to the target do not alter an
        /// earlier change set or the baseline.
        /// </summary>
        [Fact]
        public void Snapshot_Detached_LaterEditsDoNotAlterEarlier()
        {
            Order order = NewOrder();
            ChangeTracker<Order> tracker = NewTracker(order);

            order.Total = 12m;
            ChangeSet first = tracker.Checkpoint();

            order.Total = 20m;
            ChangeSet second = tracker.Checkpoint();

            ChangeEntry firstEntry = Assert.Single(first.Changes);
            ChangeEntry secondEntry = Assert.Single(second.Changes);
            Assert.Equal(12m, firstEntry.NewValue!.GetValue<decimal>());
            Assert.Equal(20m, secondEntry.NewValue!.GetValue<decimal>());
            Assert.Equal(12m, tracker.History[0].Changes[0].NewValue!.GetValue<decimal>());
            Assert.Equal(20m, tracker.GetChangesSinceBaseline()[0].NewValue!.GetValue<decimal>());
        }

        /// <summary>
        /// Proves an object with a delegate property is rejected with UnsupportedSnapshotException.
        /// </summary>
        [Fact]
        public void UnsupportedType_ThrowsUnsupportedSnapshot()
        {
            DelegateOrder order = new DelegateOrder();
            order.Callback = delegate { };

            UnsupportedSnapshotException exception = Assert.Throws<UnsupportedSnapshotException>(
                delegate { new ChangeTracker<DelegateOrder>(order, NewOptions()); });

            Assert.NotNull(exception.InnerException);
        }

        private static ChangeTrackingOptions NewOptions()
        {
            return NewOptions(new ManualTimeProvider(BaseTime));
        }

        private static ChangeTrackingOptions NewOptions(TimeProvider timeProvider)
        {
            return new ChangeTrackingOptions(
                new JsonSerializerOptions(),
                new Dictionary<string, string>(StringComparer.Ordinal),
                timeProvider);
        }

        private static Order NewOrder()
        {
            return new Order
            {
                Id = "o-1",
                Total = 10m,
                Ship = new Address { City = "A", Zip = "10001" },
                Lines = new List<Line>(),
            };
        }

        private static ChangeTracker<Order> NewTracker(Order order)
        {
            return new ChangeTracker<Order>(order, NewOptions());
        }

        private static ChangeTracker<Order> NewTracker(Order order, TimeProvider timeProvider)
        {
            return new ChangeTracker<Order>(order, NewOptions(timeProvider));
        }

        private sealed class Address
        {
            public string City { get; set; } = string.Empty;

            public string Zip { get; set; } = string.Empty;
        }

        private sealed class CyclicNode
        {
            public CyclicNode? Next { get; set; }
        }

        private sealed class DelegateOrder
        {
            public Action? Callback { get; set; }
        }

        private sealed class Line
        {
            public int Qty { get; set; }

            public string Sku { get; set; } = string.Empty;
        }

        private sealed class Order
        {
            public string Id { get; set; } = string.Empty;

            public List<Line> Lines { get; set; } = new List<Line>();

            public Address Ship { get; set; } = new Address();

            public decimal Total { get; set; }
        }
    }
}
