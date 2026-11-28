// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-28 Jesus is King ✝️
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
    internal sealed class FakeConnection : IVoiceConnection
    {
        private readonly string _roomId;
        private Action _onFirstRoomIdRead;

        public FakeConnection(string userId, string roomId)
        {
            UserId = userId;
            _roomId = roomId;
        }

        /// <summary>
        /// Runs once on the first RoomId read. VoiceRegistry.Admit reads RoomId after its invalidation check and before
        /// Attach, so this forces an Invalidate into exactly that window, deterministically.
        /// </summary>
        public FakeConnection(string userId, string roomId, Action onFirstRoomIdRead) : this(userId, roomId)
        {
            _onFirstRoomIdRead = onFirstRoomIdRead;
        }

        public long ConnectionId { get; set; }
        public string UserId { get; }

        public string RoomId
        {
            get
            {
                Action hook = _onFirstRoomIdRead;
                _onFirstRoomIdRead = null;
                if (hook != null)
                {
                    hook();
                }
                return _roomId;
            }
        }
        public List<byte[]> Frames { get; } = new List<byte[]>();
        public VoiceCloseReason ClosedWith { get; private set; }

        public int Enqueue(byte[] frame)
        {
            Frames.Add(frame);
            return 0;
        }

        public void Close(VoiceCloseReason reason)
        {
            if (ClosedWith == VoiceCloseReason.None)
            {
                ClosedWith = reason;
            }
        }
    }

    public class VoiceTokenTests
    {
        private static readonly byte[] Secret = Encoding.UTF8.GetBytes("0123456789abcdef0123456789abcdef");
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

        [Fact]
        public void ValidToken_RoundTripsClaims()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "party:42", Now, TimeSpan.FromMinutes(5));
            VoiceToken claims;
            Assert.Equal(VoiceTokenError.None, new VoiceTokenValidator(Secret).Validate(token, Now.AddSeconds(10), out claims));
            Assert.Equal("user-1", claims.UserId);
            Assert.Equal("party:42", claims.RoomId);
            Assert.Equal(300, claims.ExpiresAtUnixSeconds - claims.IssuedAtUnixSeconds);
        }

        [Fact]
        public void WrongSecret_IsBadSignature()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now, TimeSpan.FromMinutes(1));
            VoiceToken claims;
            byte[] other = Encoding.UTF8.GetBytes("ffffffffffffffffffffffffffffffff");
            Assert.Equal(VoiceTokenError.BadSignature, new VoiceTokenValidator(other).Validate(token, Now, out claims));
            Assert.Null(claims);
        }

        [Fact]
        public void TamperedPayload_IsBadSignature()
        {
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(Secret);
            string a = issuer.Issue("user-1", "room", Now, TimeSpan.FromMinutes(1));
            string b = issuer.Issue("user-2", "room", Now, TimeSpan.FromMinutes(1));
            string forged = b.Substring(0, b.IndexOf('.')) + a.Substring(a.IndexOf('.'));
            VoiceToken claims;
            Assert.Equal(VoiceTokenError.BadSignature, new VoiceTokenValidator(Secret).Validate(forged, Now, out claims));
        }

        [Fact]
        public void ExpiredToken_IsRejected()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now, TimeSpan.FromMinutes(5));
            VoiceToken claims;
            Assert.Equal(VoiceTokenError.Expired, new VoiceTokenValidator(Secret).Validate(token, Now.AddSeconds(300), out claims));
        }

        [Fact]
        public void FutureToken_IsNotYetValid()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now.AddMinutes(2), TimeSpan.FromMinutes(1));
            VoiceToken claims;
            Assert.Equal(VoiceTokenError.NotYetValid, new VoiceTokenValidator(Secret).Validate(token, Now, out claims));
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("a.b.c")]
        [InlineData(".abc")]
        [InlineData("abc.")]
        [InlineData("!!!.???")]
        public void MalformedToken_IsRejectedWithoutThrowing(string token)
        {
            VoiceToken claims;
            VoiceTokenError error = new VoiceTokenValidator(Secret).Validate(token, Now, out claims);
            Assert.NotEqual(VoiceTokenError.None, error);
            Assert.Null(claims);
        }

        [Fact]
        public void Issuer_RefusesLifetimeOverFiveMinutes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceTokenIssuer(Secret).Issue("u", "r", Now, TimeSpan.FromSeconds(301)));
        }

        [Fact]
        public void Issuer_RefusesInvalidIds()
        {
            Assert.Throws<ArgumentException>(() => new VoiceTokenIssuer(Secret).Issue("bad|id", "r", Now, TimeSpan.FromMinutes(1)));
        }

        [Fact]
        public void ShortSecret_FailsFast()
        {
            Assert.Throws<ArgumentException>(() => new VoiceTokenValidator(new byte[16]));
            Assert.Throws<ArgumentException>(() => new VoiceTokenIssuer(new byte[16]));
        }
    }

    public class VoiceProtocolTests
    {
        [Theory]
        [InlineData("party:42", true)]
        [InlineData("guild:ad-astra:7", true)]
        [InlineData("prox:server-1:scene.2", true)]
        [InlineData("anointed-room-slug", true)]
        [InlineData("user@example", true)]
        [InlineData("", false)]
        [InlineData("has space", false)]
        [InlineData("pipe|sep", false)]
        [InlineData("café", false)]
        public void IsValidId_FollowsTheRules(string id, bool expected)
        {
            Assert.Equal(expected, VoiceProtocol.IsValidId(id));
        }

        [Fact]
        public void IsValidId_RejectsNullAndTooLong()
        {
            Assert.False(VoiceProtocol.IsValidId(null));
            Assert.False(VoiceProtocol.IsValidId(new string('a', VoiceProtocol.MaxIdLength + 1)));
            Assert.True(VoiceProtocol.IsValidId(new string('a', VoiceProtocol.MaxIdLength)));
        }

        [Theory]
        [InlineData(4, false)]
        [InlineData(5, true)]
        [InlineData(1279, true)]
        [InlineData(1280, false)]
        public void AudioPayloadLength_Limits(int length, bool expected)
        {
            Assert.Equal(expected, VoiceProtocol.IsValidAudioPayloadLength(length));
        }

        [Fact]
        public void ServerOnlyTypes_AreNotAllowedFromClients()
        {
            Assert.Equal(-1, VoiceProtocol.MaxClientPayload(VoiceFrameType.AudioOut));
            Assert.Equal(-1, VoiceProtocol.MaxClientPayload(VoiceFrameType.Unknown));
            Assert.Equal(VoiceProtocol.MaxAudioPayload, VoiceProtocol.MaxClientPayload(VoiceFrameType.Audio));
        }

        [Fact]
        public void AudioOut_RoundTrips()
        {
            byte[] clientPayload = new byte[] { 0, 0, 0, 9, 0xAA, 0xBB };
            byte[] frame = VoiceProtocol.BuildAudioOut(Encoding.ASCII.GetBytes("speaker"), clientPayload);
            Assert.Equal((byte)VoiceFrameType.AudioOut, frame[0]);
            int idLength;
            uint sequence;
            int opusOffset;
            Assert.True(VoiceProtocol.TryParseAudioOut(frame.AsSpan(VoiceProtocol.HeaderSize), out idLength, out sequence, out opusOffset));
            Assert.Equal(7, idLength);
            Assert.Equal(9u, sequence);
            Assert.Equal(0xAA, frame[VoiceProtocol.HeaderSize + opusOffset]);
        }

        [Fact]
        public void TryParseAudioOut_RejectsShortPayload()
        {
            int idLength;
            uint sequence;
            int opusOffset;
            Assert.False(VoiceProtocol.TryParseAudioOut(new byte[] { 3, 1, 2, 3, 0, 0, 0, 1 }, out idLength, out sequence, out opusOffset));
            Assert.False(VoiceProtocol.TryParseAudioOut(new byte[0], out idLength, out sequence, out opusOffset));
        }
    }

    public class BoundedFrameQueueTests
    {
        [Fact]
        public void Full_DropsOldest()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            byte[] a = new byte[] { 1 };
            byte[] b = new byte[] { 2 };
            byte[] c = new byte[] { 3 };
            Assert.Equal(0, queue.Enqueue(a));
            Assert.Equal(0, queue.Enqueue(b));
            Assert.Equal(1, queue.Enqueue(c));
            Assert.Equal(1, queue.DroppedCount);
            byte[] first;
            byte[] second;
            byte[] none;
            Assert.True(queue.TryDequeue(out first));
            Assert.True(queue.TryDequeue(out second));
            Assert.False(queue.TryDequeue(out none));
            Assert.Same(b, first);
            Assert.Same(c, second);
        }

        [Fact]
        public void NeverGrowsPastCapacity()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(8);
            for (int i = 0; i < 1000; i++)
            {
                queue.Enqueue(new byte[1]);
            }
            Assert.Equal(8, queue.Count);
            Assert.Equal(992, queue.DroppedCount);
        }

        [Fact]
        public void Completed_IgnoresNewFrames()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            queue.Complete();
            Assert.Equal(0, queue.Enqueue(new byte[1]));
            Assert.Equal(0, queue.Count);
            Assert.True(queue.IsCompleted);
        }

        [Fact]
        public async Task WaitAsync_WakesOnEnqueue()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            Task wait = queue.WaitAsync(CancellationToken.None);
            Assert.False(wait.IsCompleted);
            queue.Enqueue(new byte[1]);
            await wait.WaitAsync(TimeSpan.FromSeconds(5));
            byte[] frame;
            Assert.True(queue.TryDequeue(out frame));
        }

        [Fact]
        public async Task WaitAsync_WakesOnComplete()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            Task wait = queue.WaitAsync(CancellationToken.None);
            queue.Complete();
            await wait.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(queue.IsCompleted);
        }

        [Fact]
        public void ZeroCapacity_FailsFast()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoundedFrameQueue(0));
        }
    }

    public class TokenBucketTests
    {
        [Fact]
        public void Burst_ThenRefusesUntilRefill()
        {
            long t = 0;
            TokenBucket bucket = new TokenBucket(50, 5, t);
            for (int i = 0; i < 5; i++)
            {
                Assert.True(bucket.TryTake(1, t));
            }
            Assert.False(bucket.TryTake(1, t));
            t += Stopwatch.Frequency / 5;
            Assert.True(bucket.TryTake(5, t));
            Assert.False(bucket.TryTake(1, t));
        }

        [Fact]
        public void NeverExceedsBurst()
        {
            TokenBucket bucket = new TokenBucket(1000, 10, 0);
            Assert.False(bucket.TryTake(11, Stopwatch.Frequency * 100));
            Assert.True(bucket.TryTake(10, Stopwatch.Frequency * 100));
        }

        [Fact]
        public void ByteBudget_LimitsOversizeTraffic()
        {
            TokenBucket bytes = new TokenBucket(16000, 16000, 0);
            Assert.True(bytes.TryTake(1279, 0));
            int accepted = 1;
            for (int i = 0; i < 100; i++)
            {
                if (bytes.TryTake(1279, 0))
                {
                    accepted++;
                }
            }
            Assert.Equal(12, accepted);
        }

        [Fact]
        public void InvalidRate_FailsFast()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TokenBucket(0, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TokenBucket(1, 0, 0));
        }
    }

    public class VoiceRoomTests
    {
        private static readonly byte[] Frame = new byte[] { 1, 2, 3 };

        [Fact]
        public void NoAllowedSet_HearsNothing()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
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
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            FakeConnection c = new FakeConnection("c", "r");
            Join(room, a);
            Join(room, b);
            Join(room, c);
            room.SetAllowed("b", new[] { "a" });
            int dropped;
            Assert.Equal(1, room.Forward("a", Frame, out dropped));
            Assert.Single(b.Frames);
            Assert.Empty(c.Frames);
            Assert.Empty(a.Frames);
        }

        [Fact]
        public void SetAllowed_ReplacesPreviousSet()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, b);
            room.SetAllowed("b", new[] { "a" });
            room.SetAllowed("b", new[] { "c" });
            int dropped;
            Assert.Equal(0, room.Forward("a", Frame, out dropped));
            Assert.Equal(1, room.Forward("c", Frame, out dropped));
            Assert.False(room.IsAllowed("b", "a"));
        }

        [Fact]
        public void ChangeAllowed_AddsAndRemoves()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            room.ChangeAllowed("b", new[] { "a", "c" }, new string[0]);
            Assert.True(room.IsAllowed("b", "a"));
            room.ChangeAllowed("b", new string[0], new[] { "a" });
            Assert.False(room.IsAllowed("b", "a"));
            Assert.True(room.IsAllowed("b", "c"));
        }

        [Fact]
        public void ListenerCannotAllowItself_AndCapApplies()
        {
            VoiceRoom room = new VoiceRoom("r", 2, 0);
            room.SetAllowed("b", new[] { "b", "x", "y", "z" });
            Assert.False(room.IsAllowed("b", "b"));
            Assert.True(room.IsAllowed("b", "x"));
            Assert.True(room.IsAllowed("b", "y"));
            Assert.False(room.IsAllowed("b", "z"));
        }

        [Fact]
        public void MutedSpeaker_ReachesNobody()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, b);
            room.SetAllowed("b", new[] { "a" });
            room.SetMuted("a", true);
            int dropped;
            Assert.Equal(0, room.Forward("a", Frame, out dropped));
            room.SetMuted("a", false);
            Assert.Equal(1, room.Forward("a", Frame, out dropped));
        }

        [Fact]
        public void Attach_ReturnsReplacedConnection_AndDetachKeepsReplacement()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            FakeConnection first = new FakeConnection("a", "r");
            FakeConnection second = new FakeConnection("a", "r");
            IVoiceConnection previous;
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
        public void Detach_DropsTheLeaversAllowedSet()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            FakeConnection a = new FakeConnection("a", "r");
            FakeConnection b = new FakeConnection("b", "r");
            Join(room, a);
            Join(room, b);
            room.SetAllowed("a", new[] { "b" });
            room.SetAllowed("b", new[] { "a" });
            Assert.Equal(2, room.AllowedSetCount);
            room.Detach(a, 5);
            Assert.Equal(1, room.AllowedSetCount);
            Assert.False(room.IsAllowed("a", "b"));
            int dropped;
            Assert.Equal(0, room.Forward("b", new byte[1], out dropped));
        }

        [Fact]
        public void EvictedRoom_RefusesEveryMutator()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 10);
            Assert.False(room.TryEvict(9));
            Assert.True(room.TryEvict(10));
            Assert.True(room.IsEvicted);
            IVoiceConnection previous;
            Assert.False(room.Attach(new FakeConnection("a", "r"), out previous));
            Assert.False(room.SetAllowed("a", new[] { "b" }));
            Assert.False(room.ChangeAllowed("a", new[] { "b" }, new string[0]));
            Assert.False(room.SetMuted("a", true));
        }

        [Fact]
        public void RoomWithMembers_IsNeverEvicted()
        {
            VoiceRoom room = new VoiceRoom("r", 16, 0);
            Join(room, new FakeConnection("a", "r"));
            Assert.False(room.TryEvict(long.MaxValue));
        }

        internal static void Join(VoiceRoom room, IVoiceConnection connection)
        {
            IVoiceConnection previous;
            Assert.True(room.Attach(connection, out previous));
        }
    }

    public class VoiceRegistryTests
    {
        private long _now = 1000;

        private VoiceRegistry NewRegistry(int maxRooms)
        {
            VoiceServerOptions options = new VoiceServerOptions();
            options.MaxRooms = maxRooms;
            return new VoiceRegistry(options, new VoiceMetrics(), () => _now);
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
        public void Churn_NeverHitsRoomCap()
        {
            VoiceRegistry registry = NewRegistry(2);
            VoiceCloseReason reason;
            for (int i = 0; i < 500; i++)
            {
                FakeConnection c = new FakeConnection("u" + i, "room-" + i);
                Assert.NotNull(registry.Admit(c, 1, out reason));
                registry.Apply(VoiceControlCommand.SetAllowed("room-" + i, "u" + i, new[] { "x" }), 1);
                registry.Remove(c);
            }
            Assert.Equal(0, registry.RoomCount);
            Assert.NotNull(registry.Admit(new FakeConnection("z", "room-final"), 1, out reason));
        }

        [Fact]
        public void Sweep_EvictsRoomsNobodyJoined_AfterMaxAge()
        {
            VoiceRegistry registry = NewRegistry(1);
            registry.Apply(VoiceControlCommand.SetAllowed("prepared", "a", new[] { "b" }), 1);
            Assert.Equal(1, registry.RoomCount);
            _now += VoiceRegistry.EmptyRoomMaxAgeSeconds - 1;
            Assert.Equal(0, registry.SweepEmptyRooms());
            _now += 1;
            Assert.Equal(1, registry.SweepEmptyRooms());
            Assert.Equal(0, registry.RoomCount);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("c", "other"), 1, out reason));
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
        public void InvalidateBetweenCheckAndAttach_StillRejectsAndCloses()
        {
            VoiceRegistry registry = NewRegistry(10);
            VoiceCloseReason reason;
            Assert.NotNull(registry.Admit(new FakeConnection("other", "party:race"), 1000, out reason));
            FakeConnection racer = new FakeConnection("racer", "party:race", () => registry.Invalidate("racer", 1010));
            Assert.Null(registry.Admit(racer, 1000, out reason));
            Assert.Equal(VoiceCloseReason.Invalidated, reason);
            Assert.Equal(1, registry.FindRoom("party:race").MemberCount);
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
        public void MuteFromControl_StopsForwarding()
        {
            VoiceRegistry registry = NewRegistry(10);
            FakeConnection b = new FakeConnection("b", "r");
            VoiceCloseReason reason;
            VoiceRoom room = registry.Admit(b, 1, out reason);
            registry.Apply(VoiceControlCommand.SetAllowed("r", "b", new[] { "a" }), 1);
            registry.Apply(VoiceControlCommand.Mute("r", "a"), 1);
            int dropped;
            Assert.Equal(0, room.Forward("a", new byte[1], out dropped));
            registry.Apply(VoiceControlCommand.Unmute("r", "a"), 1);
            Assert.Equal(1, room.Forward("a", new byte[1], out dropped));
        }
    }

    public class VoiceControlCodecTests
    {
        [Fact]
        public void ChangeAllowed_RoundTrips()
        {
            VoiceControlCommand command = VoiceControlCommand.ChangeAllowed("prox:s1:scene", "listener", new[] { "a", "b" }, new[] { "c" });
            VoiceControlCommand decoded;
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(command), out decoded));
            Assert.Equal(VoiceControlOp.ChangeAllowed, decoded.Op);
            Assert.Equal("prox:s1:scene", decoded.RoomId);
            Assert.Equal("listener", decoded.UserId);
            Assert.Equal(2, decoded.Add.Count);
            Assert.Equal("a", decoded.Add[0]);
            Assert.Equal("b", decoded.Add[1]);
            Assert.Equal("c", Assert.Single(decoded.Remove));
        }

        [Fact]
        public void Invalidate_AndCloseRoom_RoundTrip()
        {
            VoiceControlCommand decoded;
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(VoiceControlCommand.Invalidate("u")), out decoded));
            Assert.Equal(VoiceControlOp.Invalidate, decoded.Op);
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(VoiceControlCommand.CloseRoom("room-slug")), out decoded));
            Assert.Equal("room-slug", decoded.RoomId);
        }

        [Fact]
        public void Encode_RejectsInvalidIds()
        {
            Assert.Throws<ArgumentException>(() => VoiceControlCodec.Encode(VoiceControlCommand.Mute("room", "bad id")));
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0 })]
        [InlineData(new byte[] { 99, 0, 0, 0, 0, 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 1, 1, (byte)'x', 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0, 0, 0, 7 })]
        [InlineData(new byte[] { 3, 9, (byte)'r' })]
        public void TryDecode_RejectsMalformed(byte[] payload)
        {
            VoiceControlCommand decoded;
            Assert.False(VoiceControlCodec.TryDecode(payload, out decoded));
            Assert.Null(decoded);
        }

        [Fact]
        public void TryDecode_AcceptsMinimalMute()
        {
            VoiceControlCommand decoded;
            Assert.True(VoiceControlCodec.TryDecode(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0, 0, 0 }, out decoded));
            Assert.Equal(VoiceControlOp.Mute, decoded.Op);
        }
    }
}
