// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.Objects
{
    [Collection("Sequential")]
    public sealed class IPBlacklistExpiryTests : IDisposable
    {
        private readonly TestClock _clock = new TestClock();

        public IPBlacklistExpiryTests()
        {
            Reset();
        }

        [Fact]
        public void BanningAgain_OnlyLengthens_NeverShortens()
        {
            List<BannedIP> raised = new List<BannedIP>();
            IPBlacklist.IPBanned += (sender, ban) => raised.Add(ban);

            IPBlacklist.AddBannedIP("192.0.2.3", "long", TimeSpan.FromHours(1));
            IPBlacklist.AddBannedIP("192.0.2.3", "short", TimeSpan.FromMinutes(1));
            Assert.Single(raised);
            Assert.Equal("long", IPBlacklist.GetBlockReason("192.0.2.3"));

            IPBlacklist.AddBannedIP("192.0.2.3", "permanent");
            Assert.Equal(2, raised.Count);
            Assert.Null(raised[1].ExpiresAt);
            IPBlacklist.AddBannedIP("192.0.2.3", "later temp", TimeSpan.FromDays(1));
            Assert.Equal(2, raised.Count);
            Assert.Equal("permanent", IPBlacklist.GetBlockReason("192.0.2.3"));
        }

        [Fact]
        public void BanningAnExpiredIp_ReplacesItAndRaisesTheEvent()
        {
            int raised = 0;
            IPBlacklist.IPBanned += (sender, ban) => raised++;
            IPBlacklist.AddBannedIP("192.0.2.4", "first", TimeSpan.FromMinutes(1));
            _clock.Advance(TimeSpan.FromMinutes(2));

            IPBlacklist.AddBannedIP("192.0.2.4", "second", TimeSpan.FromMinutes(1));

            Assert.Equal(2, raised);
            Assert.Equal("second", IPBlacklist.GetBlockReason("192.0.2.4"));
        }

        public void Dispose()
        {
            Reset();
        }

        [Fact]
        public void ExpiredBan_NoLongerBlocks()
        {
            IPBlacklist.AddBannedIP("192.0.2.1", "temp", TimeSpan.FromMinutes(5));
            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.1"));

            _clock.Advance(TimeSpan.FromMinutes(5));

            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.1"));
            Assert.Null(IPBlacklist.GetBlockReason("192.0.2.1"));
        }

        [Fact]
        public void NonPositiveDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => IPBlacklist.AddBannedIP("192.0.2.6", "x", TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => IPBlacklist.AddBannedIP("192.0.2.6", "x", TimeSpan.FromSeconds(-1)));
        }

        [Fact]
        public void PermanentBan_NeverExpires()
        {
            IPBlacklist.AddBannedIP("192.0.2.2", "forever");

            _clock.Advance(TimeSpan.FromDays(36500));

            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.2"));
        }

        [Fact]
        public void RemoveBannedIP_StillRaisesTheUnbanEvent()
        {
            int unbanned = 0;
            IPBlacklist.IPUnbanned += (sender, ip) => unbanned++;
            IPBlacklist.AddBannedIP("192.0.2.18", "x", TimeSpan.FromHours(1));

            Assert.True(IPBlacklist.RemoveBannedIP("192.0.2.18"));

            Assert.Equal(1, unbanned);
            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.18"));
        }

        [Fact]
        public void RemoveExpired_DropsOnlyExpiredBans()
        {
            IPBlacklist.AddBannedIP("192.0.2.7", "short", TimeSpan.FromMinutes(1));
            IPBlacklist.AddBannedIP("192.0.2.8", "long", TimeSpan.FromHours(1));
            IPBlacklist.AddBannedIP("192.0.2.9", "permanent");
            _clock.Advance(TimeSpan.FromMinutes(2));

            Assert.Equal(1, IPBlacklist.RemoveExpired());

            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.8"));
            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.9"));
        }

        [Fact]
        public void Remove_AppliesImmediatelyWithoutRaisingTheUnbanEvent()
        {
            int unbanned = 0;
            IPBlacklist.IPUnbanned += (sender, ip) => unbanned++;
            IPBlacklist.AddBannedIP("192.0.2.17", "x");

            Assert.True(IPBlacklist.Remove("192.0.2.17"));

            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.17"));
            Assert.False(IPBlacklist.Remove("192.0.2.17"));
            Assert.False(IPBlacklist.Remove(null));
            Assert.Equal(0, unbanned);
        }

        [Fact]
        public void ReplaceAll_RejectsBadInput_AndKeepsTheOldList()
        {
            IPBlacklist.AddBannedIP("192.0.2.16", "keep");

            Assert.Throws<ArgumentNullException>(() => IPBlacklist.ReplaceAll(NullArgument.Of<IEnumerable<BannedIP>>()));
            Assert.Throws<ArgumentNullException>(() => IPBlacklist.ReplaceAll(new BannedIP[] { NullArgument.Of<BannedIP>() }));
            Assert.Throws<ArgumentException>(() => IPBlacklist.ReplaceAll(new[] { new BannedIP("id", null, null, "no ip") }));

            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.16"));
        }

        [Fact]
        public void ReplaceAll_ReplacesTheWholeListAndRaisesNoEvent()
        {
            int raised = 0;
            IPBlacklist.IPBanned += (sender, ban) => raised++;
            IPBlacklist.AddBannedIP("192.0.2.10", "old");
            raised = 0;

            int applied = IPBlacklist.ReplaceAll(new List<BannedIP>
            {
                new BannedIP("id1", "192.0.2.11", "2001:db8::11", "db ban") { ExpiresAt = _clock.GetUtcNow().AddHours(1) },
                new BannedIP("id2", "192.0.2.12", null, "permanent db ban")
            });

            Assert.Equal(3, applied);
            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.10"));
            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.11"));
            Assert.True(IPBlacklist.IsIPBlocked("2001:db8::11"));
            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.12"));
            Assert.Equal(0, raised);
        }

        [Fact]
        public void ReplaceAll_SkipsExpiredBansAndHonorsTheirExpiryLater()
        {
            IPBlacklist.ReplaceAll(new List<BannedIP>
            {
                new BannedIP("id1", "192.0.2.13", null, "expired") { ExpiresAt = _clock.GetUtcNow().AddMinutes(-1) },
                new BannedIP("id2", "192.0.2.14", null, "soon") { ExpiresAt = _clock.GetUtcNow().AddMinutes(5) }
            });

            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.13"));
            Assert.True(IPBlacklist.IsIPBlocked("192.0.2.14"));
            _clock.Advance(TimeSpan.FromMinutes(6));
            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.14"));
        }

        [Fact]
        public async Task ReplaceAll_WhileReadersRun_NeverThrows()
        {
            List<BannedIP> list = new List<BannedIP> { new BannedIP("id", "192.0.2.19", null, "x") };
            using (System.Threading.CancellationTokenSource stop = new System.Threading.CancellationTokenSource())
            {
                Task reader = Task.Run(() =>
                {
                    while (!stop.IsCancellationRequested)
                    {
                        IPBlacklist.IsIPBlocked("192.0.2.19");
                        IPBlacklist.AddBannedIP("192.0.2.20", "y", TimeSpan.FromMinutes(1));
                        IPBlacklist.Remove("192.0.2.20");
                    }
                });

                for (int i = 0; i < 2000; i++)
                {
                    IPBlacklist.ReplaceAll(list);
                }
                await stop.CancelAsync();
                await reader;

                Assert.True(IPBlacklist.IsIPBlocked("192.0.2.19"));
            }
        }

        [Fact]
        public void ReplaceAll_WithEmptyList_UnblocksEveryone()
        {
            IPBlacklist.AddBannedIP("192.0.2.15", "x");

            IPBlacklist.ReplaceAll(new List<BannedIP>());

            Assert.False(IPBlacklist.IsIPBlocked("192.0.2.15"));
        }

        [Fact]
        public void TimedBan_CarriesItsExpiryInTheEvent()
        {
            BannedIP? seen = null;
            IPBlacklist.IPBanned += (sender, ban) => seen = ban;

            IPBlacklist.AddBannedIP("192.0.2.5", "temp", TimeSpan.FromMinutes(10));

            Assert.NotNull(seen);
            Assert.Equal(_clock.GetUtcNow().AddMinutes(10), seen.ExpiresAt);
        }

        private void Reset()
        {
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            IPBlacklist.Time = _clock;
        }
    }
}
