// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{

    public class VoiceRegistryTests
    {
        private long _now = 1000;

        [Fact]
        public void Churn_WithoutHostState_NeverHitsRoomCap()
        {
            VoiceRegistry registry = NewRegistry(2);
            VoiceCloseReason reason;
            for (int i = 0; i < 500; i++)
            {
                FakeConnection c = new FakeConnection("u" + i, "room-" + i);
                Assert.NotNull(registry.Admit(c, 1, out reason));
                registry.Remove(c);
            }
            Assert.Equal(0, registry.RoomCount);
            Assert.NotNull(registry.Admit(new FakeConnection("z", "room-final"), 1, out reason));
        }

        [Fact]
        public void CloseRoom_DropsEveryone()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            VoiceCloseReason reason;
            registry.Admit(a, 1, out reason);
            registry.Admit(b, 1, out reason);
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.CloseRoom("r"), 2));
            Assert.Equal(VoiceCloseReason.RoomClosed, a.ClosedWith);
            Assert.Equal(VoiceCloseReason.RoomClosed, b.ClosedWith);
            Assert.Null(registry.FindRoom("r"));
        }

        [Fact]
        public void InvalidateBetweenCheckAndAttach_EvictsRoomItCreated()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            FakeConnection racer = new FakeConnection("solo", "party:solo", () => registry.Invalidate("solo", 1010));
            Assert.Null(registry.Admit(racer, 1000, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            Assert.Equal(0, registry.RoomCount);
        }

        [Fact]
        public void InvalidateBetweenCheckAndAttach_StillRejectsAndCloses()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("other", "party:race"), 1000, out reason));
            FakeConnection racer = new FakeConnection("racer", "party:race", () => registry.Invalidate("racer", 1010));
            Assert.Null(registry.Admit(racer, 1000, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            VoiceRoom? raceRoom = registry.FindRoom("party:race");
            Assert.NotNull(raceRoom);
            Assert.Equal(1, raceRoom.MemberCount);
        }

        [Fact]
        public void Invalidate_DropsLiveConnection_AndBlocksOlderTokens()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection a = new FakeConnection("a", "party:1");
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(a, 1000, out reason));
            Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.Invalidate("a"), 1010));
            Assert.Equal(VoiceCloseReason.Invalidated, a.ClosedWith);
            Assert.Null(registry.FindRoom("party:1"));
            Assert.Equal(0, registry.RoomCount);
            Assert.Null(registry.Admit(new FakeConnection("a", "party:1"), 1005, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            Assert.NotNull(registry.Admit(new FakeConnection("a", "party:1"), 1011, out reason));
        }

        [Fact]
        public void KickAndInvalidate_EvictEmptiedRooms()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            registry.Admit(new FakeConnection("a", "r1"), 1, out reason);
            registry.Admit(new FakeConnection("b", "r2"), 1, out reason);
            registry.Apply(VoiceControlCommand.Kick("r1", "a"), 2);
            registry.Apply(VoiceControlCommand.Invalidate("b"), 2);
            Assert.Equal(0, registry.RoomCount);
        }

        [Fact]
        public void Kick_DropsOnlyThatRoom()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection inRoom1 = new FakeConnection("a", "room1");
            FakeConnection inRoom2 = new FakeConnection("a", "room2");
            VoiceCloseReason reason;
            registry.Admit(inRoom1, 1, out reason);
            registry.Admit(inRoom2, 1, out reason);
            registry.Apply(VoiceControlCommand.Kick("room1", "a"), 2);
            Assert.Equal(VoiceCloseReason.Kicked, inRoom1.ClosedWith);
            Assert.Equal(VoiceCloseReason.None, inRoom2.ClosedWith);
        }

        [Fact]
        public void LastLeave_EvictsRoom()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection a = new FakeConnection("a", "party:1");
            FakeConnection b = new FakeConnection("b", "party:1");
            VoiceCloseReason reason;
            registry.Admit(a, 1, out reason);
            registry.Admit(b, 1, out reason);
            registry.Remove(a);
            Assert.Equal(1, registry.RoomCount);
            registry.Remove(b);
            Assert.Equal(0, registry.RoomCount);
        }

        [Fact]
        public void LeaveThenRejoin_KeepsHostMutes()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            FakeConnection loud = new FakeConnection("loud", "party:m");
            Assert.NotNull(registry.Admit(loud, 1, out reason));
            registry.Apply(VoiceControlCommand.Mute("party:m", "loud"), 1);
            registry.Remove(loud);
            _now += 10;
            VoiceRoom? room = registry.Admit(new FakeConnection("loud", "party:m"), 1, out reason);
            Assert.NotNull(room);
            Assert.True(room.IsMuted("loud"));
        }

        [Fact]
        public void MaxRooms_AfterChurnWithHostState_ReclaimsExpiredRooms()
        {
            VoiceRegistry registry = NewRegistry(2);
            VoiceCloseReason reason;
            for (int i = 0; i < 50; i++)
            {
                FakeConnection c = new FakeConnection("u" + i, "room-" + i);
                Assert.Equal(VoiceControlStatus.Ok, registry.Apply(VoiceControlCommand.SetAllowed("room-" + i, "u" + i, new[] { "x" }), 1));
                Assert.NotNull(registry.Admit(c, 1, out reason));
                registry.Remove(c);
                _now += VoiceRegistry.EmptyRoomMaxAgeSeconds / 2 + 1;
            }
            Assert.True(registry.RoomCount <= 2);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds;
            registry.SweepEmptyRooms();
            Assert.Equal(0, registry.RoomCount);
            registry.Apply(VoiceControlCommand.Mute("held-1", "a"), 1);
            registry.Apply(VoiceControlCommand.Mute("held-2", "a"), 1);
            Assert.Null(registry.Admit(new FakeConnection("z", "room-full"), 1, out reason));
            Assert.Equal(VoiceCloseReason.ServerFull, reason);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds;
            Assert.NotNull(registry.Admit(new FakeConnection("z", "room-full"), 1, out reason));
        }

        [Fact]
        public void MuteFromControl_StopsForwarding()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection b = new FakeConnection("b", "r");
            VoiceCloseReason reason;
            VoiceRoom? room = registry.Admit(b, 1, out reason);
            registry.Apply(VoiceControlCommand.SetAllowed("r", "b", new[] { "a" }), 1);
            registry.Apply(VoiceControlCommand.Mute("r", "a"), 1);
            int dropped;
            Assert.NotNull(room);
            Assert.Equal(0, room.Forward("a", new byte[1], out dropped));
            registry.Apply(VoiceControlCommand.Unmute("r", "a"), 1);
            Assert.Equal(1, room.Forward("a", new byte[1], out dropped));
        }

        [Fact]
        public void PushThenConnect_WithinTtl_KeepsState()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            registry.Apply(VoiceControlCommand.SetAllowed("party:p", "listener", new[] { "speaker" }), 1);
            registry.Apply(VoiceControlCommand.Mute("party:p", "loud"), 1);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds - 1;
            Assert.Equal(0, registry.SweepEmptyRooms());
            FakeConnection listener = new FakeConnection("listener", "party:p");
            VoiceRoom? room = registry.Admit(listener, 1, out reason);
            Assert.NotNull(room);
            Assert.True(room.IsAllowed("listener", "speaker"));
            Assert.True(room.IsMuted("loud"));
            int dropped;
            Assert.Equal(1, room.Forward("speaker", new byte[1], out dropped));
        }

        [Fact]
        public void PushThenExpire_Evicts()
        {
            VoiceRegistry registry = NewRegistry(10);
            registry.Apply(VoiceControlCommand.SetAllowed("party:x", "listener", new[] { "speaker" }), 1);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds;
            Assert.Equal(1, registry.SweepEmptyRooms());
            Assert.Null(registry.FindRoom("party:x"));
        }

        [Fact]
        public void PushThenOldDetach_NewAttach_SpeakerStillHeard()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            FakeConnection old = new FakeConnection("listener", "party:r");
            Assert.NotNull(registry.Admit(old, 1, out reason));
            registry.Apply(VoiceControlCommand.SetAllowed("party:r", "listener", new[] { "speaker" }), 1);
            registry.Remove(old);
            Assert.Equal(1, registry.RoomCount);
            FakeConnection fresh = new FakeConnection("listener", "party:r");
            VoiceRoom? room = registry.Admit(fresh, 1, out reason);
            int dropped;
            Assert.NotNull(room);
            Assert.Equal(1, room.Forward("speaker", new byte[1], out dropped));
            Assert.Single(fresh.Frames);
        }

        [Fact]
        public void RoomCap_RefusesNewRooms()
        {
            VoiceRegistry registry = NewRegistry(1);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("a", "r1"), 1, out reason));
            Assert.Null(registry.Admit(new FakeConnection("b", "r2"), 1, out reason));
            Assert.Equal(VoiceCloseReason.ServerFull, reason);
            Assert.Equal(VoiceControlStatus.RoomLimitReached, registry.Apply(VoiceControlCommand.Mute("r3", "a"), 1));
        }

        [Fact]
        public void SecondJoin_ReplacesFirst()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection first = new FakeConnection("a", "r");
            VoiceCloseReason reason;
            registry.Admit(first, 1, out reason);
            registry.Admit(new FakeConnection("a", "r"), 1, out reason);
            Assert.Equal(VoiceCloseReason.Replaced, first.ClosedWith);
        }

        [Fact]
        public void Sweep_EvictsRoomsNobodyJoined_AfterMaxAge()
        {
            VoiceRegistry registry = NewRegistry(1);
            registry.Apply(VoiceControlCommand.SetAllowed("prepared", "a", new[] { "b" }), 1);
            Assert.Equal(1, registry.RoomCount);
            Assert.Null(registry.Admit(new FakeConnection("c", "other"), 1, out VoiceCloseReason full));
            Assert.Equal(VoiceCloseReason.ServerFull, full);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds - 1;
            Assert.Equal(0, registry.SweepEmptyRooms());
            _now += 1;
            Assert.Equal(1, registry.SweepEmptyRooms());
            Assert.Equal(0, registry.RoomCount);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("c", "other"), 1, out reason));
        }

        private VoiceRegistry NewRegistry(int maxRooms)
        {
            VoiceServerOptions options = new VoiceServerOptions();
            options.MaxRooms = maxRooms;
            return new VoiceRegistry(options, new VoiceMetrics(), () => _now);
        }
    }
}

