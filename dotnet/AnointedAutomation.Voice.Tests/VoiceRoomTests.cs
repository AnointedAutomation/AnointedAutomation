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

    public class VoiceRoomTests
    {
        private static readonly byte[] Frame = new byte[] { 1, 2, 3 };

        [Fact]
        public void Attach_ReturnsReplacedConnection_AndDetachKeepsReplacement()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection first = new FakeConnection("a", "r");
            FakeConnection second = new FakeConnection("a", "r");
            IVoiceConnection? previous;
            Assert.True(room.Attach(first, out previous));
            Assert.Null(previous);
            Assert.True(room.Attach(second, out previous));
            Assert.Same(first, previous);
            Assert.False(room.Detach(first, 1));
            Assert.Equal(1, room.MemberCount);
            Assert.True(room.Detach(second, 1));
            Assert.Equal(0, room.MemberCount);
        }

        [Fact]
        public void ChangeAllowed_AddsAndRemoves()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            room.ChangeAllowed("b", new[] { "a", "c" }, new string[0], 0);
            Assert.True(room.IsAllowed("b", "a"));
            room.ChangeAllowed("b", new string[0], new[] { "a" }, 0);
            Assert.False(room.IsAllowed("b", "a"));
            Assert.True(room.IsAllowed("b", "c"));
        }

        [Fact]
        public void DepartedMembersState_Expires_WhileOthersStay()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, a);
            Join(room, b);
            room.SetAllowed("a", new[] { "b" }, 0);
            room.SetAllowed("b", new[] { "a" }, 0);
            room.SetMuted("a", true, 0);
            room.Detach(a, 100);
            Assert.Equal(0, room.ExpireHostState(99));
            Assert.Equal(1, room.ExpireHostState(100));
            Assert.False(room.IsAllowed("a", "b"));
            Assert.False(room.IsMuted("a"));
            Assert.True(room.IsAllowed("b", "a"));
            Assert.Equal(1, room.AllowedSetCount);
            Assert.False(room.TryEvict(100));
        }

        [Fact]
        public void Detach_KeepsTheLeaversAllowedSet_RevokeDropsIt()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, a);
            Join(room, b);
            room.SetAllowed("a", new[] { "b" }, 0);
            room.SetAllowed("b", new[] { "a" }, 0);
            room.Detach(a, 0);
            Assert.Equal(2, room.AllowedSetCount);
            Assert.True(room.IsAllowed("a", "b"));
            FakeConnection again = new FakeConnection("a", "r");
            Join(room, again);
            int dropped;
            Assert.Equal(1, room.Forward("b", new byte[1], out dropped));
            Assert.Same(again, room.Revoke("a", 0));
            Assert.Equal(1, room.AllowedSetCount);
            Assert.False(room.IsAllowed("a", "b"));
        }

        [Fact]
        public void EmptyRoom_WithoutHostState_EvictsAtOnce_WithHostState_OnlyAfterCutoff()
        {
            VoiceRoom bare = new VoiceRoom("bare", 16);
            Assert.True(bare.TryEvict(long.MinValue));
            VoiceRoom pushed = new VoiceRoom("pushed", 16);
            pushed.SetMuted("a", true, 10);
            Assert.False(pushed.TryEvict(9));
            Assert.True(pushed.TryEvict(10));
        }

        [Fact]
        public void EvictedRoom_RefusesEveryMutator()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            room.SetAllowed("x", new[] { "y" }, 10);
            Assert.False(room.TryEvict(9));
            Assert.True(room.TryEvict(10));
            Assert.True(room.IsEvicted);
            IVoiceConnection? previous;
            Assert.False(room.Attach(new FakeConnection("a", "r"), out previous));
            Assert.False(room.SetAllowed("a", new[] { "b" }, 0));
            Assert.False(room.ChangeAllowed("a", new[] { "b" }, new string[0], 0));
            Assert.False(room.SetMuted("a", true, 0));
        }

        [Fact]
        public void Forward_NeverVisitsDepartedListeners()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection speaker = new FakeConnection("s", "r");
            Join(room, speaker);
            for (int i = 0; i < 10; i++)
            {
                room.SetAllowed("l" + i, new[] { "s" }, 0);
            }
            int dropped;
            Assert.Equal(0, room.Forward("s", Frame, out dropped));
            FakeConnection live = new FakeConnection("l3", "r");
            Join(room, live);
            Assert.Equal(1, room.Forward("s", Frame, out dropped));
            room.Detach(live, 5);
            Assert.Equal(0, room.Forward("s", Frame, out dropped));
            Assert.Single(live.Frames);
        }

        [Fact]
        public void ListenerCannotAllowItself_AndCapApplies()
        {
            VoiceRoom room = new VoiceRoom("r", 2);
            room.SetAllowed("b", new[] { "b", "x", "y", "z" }, 0);
            Assert.False(room.IsAllowed("b", "b"));
            Assert.True(room.IsAllowed("b", "x"));
            Assert.True(room.IsAllowed("b", "y"));
            Assert.False(room.IsAllowed("b", "z"));
        }

        [Fact]
        public void MutedSpeaker_ReachesNobody()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, b);
            room.SetAllowed("b", new[] { "a" }, 0);
            room.SetMuted("a", true, 0);
            int dropped;
            Assert.Equal(0, room.Forward("a", Frame, out dropped));
            room.SetMuted("a", false, 0);
            Assert.Equal(1, room.Forward("a", Frame, out dropped));
        }

        [Fact]
        public void NoAllowedSet_HearsNothing()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, a);
            Join(room, b);
            int dropped;
            Assert.Equal(0, room.Forward("a", Frame, out dropped));
            Assert.Empty(b.Frames);
        }

        [Fact]
        public void OnlyListenersWithSpeakerInSet_Receive()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            FakeConnection c = new FakeConnection("c", "r");
            Join(room, a);
            Join(room, b);
            Join(room, c);
            room.SetAllowed("b", new[] { "a" }, 0);
            int dropped;
            Assert.Equal(1, room.Forward("a", Frame, out dropped));
            Assert.Single(b.Frames);
            Assert.Empty(c.Frames);
            Assert.Empty(a.Frames);
        }

        [Fact]
        public void ReconnectWithinTtl_KeepsState_AndLiveUserNeverExpires()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, a);
            Join(room, b);
            room.SetAllowed("a", new[] { "b" }, 0);
            room.Detach(a, 100);
            FakeConnection again = new FakeConnection("a", "r");
            Join(room, again);
            Assert.Equal(0, room.ExpireHostState(long.MaxValue));
            Assert.True(room.IsAllowed("a", "b"));
            int dropped;
            Assert.Equal(1, room.Forward("b", Frame, out dropped));
            Assert.Single(again.Frames);
        }

        [Fact]
        public void RoomWithMembers_IsNeverEvicted()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            Join(room, new FakeConnection("a", "r"));
            Assert.False(room.TryEvict(long.MaxValue));
        }

        [Fact]
        public void SetAllowed_ReplacesPreviousSet()
        {
            VoiceRoom room = new VoiceRoom("r", 16);
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, b);
            room.SetAllowed("b", new[] { "a" }, 0);
            room.SetAllowed("b", new[] { "c" }, 0);
            int dropped;
            Assert.Equal(0, room.Forward("a", Frame, out dropped));
            Assert.Equal(1, room.Forward("c", Frame, out dropped));
            Assert.False(room.IsAllowed("b", "a"));
        }

        internal static void Join(VoiceRoom room, IVoiceConnection connection)
        {
            IVoiceConnection? previous;
            Assert.True(room.Attach(connection, out previous));
        }
    }
}

