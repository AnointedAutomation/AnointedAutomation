// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>
    /// The room and player gauges: they follow what the registry really holds, including the drop paths, and never go
    /// negative or count a replaced connection twice.
    /// </summary>
    public class VoiceMetricsTests
    {
        private long _now = 1000;

        private VoiceRegistry NewRegistry(VoiceMetrics metrics)
        {
            return new VoiceRegistry(new VoiceServerOptions(), metrics, () => _now);
        }

        [Fact]
        public void RoomsActive_TracksEveryOpenRoom_AndReturnsToZero()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            const int rooms = 5;
            for (int i = 0; i < rooms; i++)
            {
                Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.Mute("room-" + i, "u"), 1));
            }
            Assert.Equal(rooms, metrics.RoomsActive);
            Assert.Equal(rooms, registry.RoomCount);

            // CloseRoom removes one room and counts it once, even though the sweep below walks over nothing for it.
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.CloseRoom("room-0"), 2));
            Assert.Equal(rooms - 1, metrics.RoomsActive);

            // The rest keep host state until it expires; the sweep evicts and counts each one exactly once.
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds;
            Assert.Equal(rooms - 1, registry.SweepEmptyRooms());
            Assert.Equal(0, metrics.RoomsActive);
            Assert.Equal(0, registry.RoomCount);
            Assert.Equal(0, registry.SweepEmptyRooms());
            Assert.Equal(0, metrics.RoomsActive);
        }

        [Fact]
        public void PlayersActive_CountsAdmittedMembers_AndReturnsToZeroThroughEveryDropPath()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            VoiceCloseReason reason;
            FakeConnection a = new FakeConnection("a", "r");
            Assert.NotNull(registry.Admit(a, 1, out reason));
            Assert.NotNull(registry.Admit(new FakeConnection("b", "r"), 1, out reason));
            Assert.NotNull(registry.Admit(new FakeConnection("c", "r"), 1, out reason));
            Assert.Equal(3, metrics.PlayersActive);
            Assert.Equal(1, metrics.RoomsActive);

            // Kick and Invalidate drop the member without going through Remove; each must count out exactly once.
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.Kick("r", "b"), 2));
            Assert.Equal(2, metrics.PlayersActive);
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.Invalidate("c"), 2));
            Assert.Equal(1, metrics.PlayersActive);

            // Remove of a connection that is not the live member is a no-op and must not decrement.
            registry.Remove(new FakeConnection("a", "r"));
            Assert.Equal(1, metrics.PlayersActive);

            registry.Remove(a);
            Assert.Equal(0, metrics.PlayersActive);
            Assert.Equal(0, metrics.RoomsActive);
            Assert.True(metrics.PlayersActive >= 0);
        }

        [Fact]
        public void PlayersActive_ReplacementKeepsTheCountAtOne()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("a", "r"), 1, out reason));
            FakeConnection replacement = new FakeConnection("a", "r");
            Assert.NotNull(registry.Admit(replacement, 1, out reason));
            Assert.Equal(1, metrics.PlayersActive);

            // The replaced connection's own Remove must not decrement the member that replaced it.
            registry.Remove(new FakeConnection("a", "r"));
            Assert.Equal(1, metrics.PlayersActive);

            registry.Remove(replacement);
            Assert.Equal(0, metrics.PlayersActive);
            Assert.Equal(0, metrics.RoomsActive);
        }

        [Fact]
        public void CloseAll_CountsEveryRoomAndPlayerOut()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("a", "r1"), 1, out reason));
            Assert.NotNull(registry.Admit(new FakeConnection("b", "r1"), 1, out reason));
            Assert.NotNull(registry.Admit(new FakeConnection("c", "r2"), 1, out reason));
            Assert.Equal(2, metrics.RoomsActive);
            Assert.Equal(3, metrics.PlayersActive);

            registry.CloseAll(VoiceCloseReason.ServerShutdown);

            Assert.Equal(0, metrics.RoomsActive);
            Assert.Equal(0, metrics.PlayersActive);
            Assert.Equal(0, registry.RoomCount);
        }

        [Fact]
        public void PlayersActive_PostAttachInvalidationDropsTheAdmittedMember()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            VoiceCloseReason reason;
            FakeConnection live = new FakeConnection("racer", "party:post");
            Assert.NotNull(registry.Admit(live, 1000, out reason));
            Assert.Equal(1, metrics.PlayersActive);

            // Admit's first invalidation check has already passed when RoomId is read, and the invalidate runs inside that
            // window, so the admission is dropped by the re-check after Attach instead of by the first check.
            FakeConnection racer = new FakeConnection("racer", "party:post", () => registry.Invalidate("racer", 1010));
            Assert.Null(registry.Admit(racer, 1000, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            Assert.Equal(VoiceCloseReason.Invalidated, live.ClosedWith);
            // The live connection left once (Invalidate) and the admitted replacement left once (the post-Attach re-check).
            Assert.Equal(0, metrics.PlayersActive);
            Assert.Equal(0, metrics.RoomsActive);
            Assert.Null(registry.FindRoom("party:post"));
        }

        [Fact]
        public void PlayersActive_RejectedAdmitIsNotCounted()
        {
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = NewRegistry(metrics);
            VoiceCloseReason reason;
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.Invalidate("blocked"), 100));
            Assert.Null(registry.Admit(new FakeConnection("blocked", "r"), 50, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            Assert.Equal(0, metrics.PlayersActive);
            Assert.Equal(0, metrics.RoomsActive);
        }
    }
}
