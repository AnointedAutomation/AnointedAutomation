// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin.Tests
#else
namespace AnointedAutomation.SSO.Tests
#endif
{

    public class InMemoryAnointedLogoutReplayStoreTests
    {
        [Fact]
        public async Task Remove_AllowsReAdd()
        {
            MutableTimeProvider clock = new MutableTimeProvider(new DateTimeOffset(2026, 10, 7, 0, 0, 0, TimeSpan.Zero));
            InMemoryAnointedLogoutReplayStore store = new InMemoryAnointedLogoutReplayStore(clock);
            Assert.True(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
            await store.RemoveAsync("j1", CancellationToken.None);
            Assert.True(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
        }

        [Fact]
        public async Task TryAdd_AfterExpiry_IsNewAgain()
        {
            MutableTimeProvider clock = new MutableTimeProvider(new DateTimeOffset(2026, 10, 7, 0, 0, 0, TimeSpan.Zero));
            InMemoryAnointedLogoutReplayStore store = new InMemoryAnointedLogoutReplayStore(clock);
            Assert.True(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
            clock.Advance(TimeSpan.FromMinutes(4));
            Assert.True(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
        }
        [Fact]
        public async Task TryAdd_NewThenDuplicate()
        {
            MutableTimeProvider clock = new MutableTimeProvider(new DateTimeOffset(2026, 10, 7, 0, 0, 0, TimeSpan.Zero));
            InMemoryAnointedLogoutReplayStore store = new InMemoryAnointedLogoutReplayStore(clock);
            Assert.True(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
            Assert.False(await store.TryAddAsync("j1", clock.Now.AddMinutes(3), CancellationToken.None));
            Assert.True(await store.TryAddAsync("j2", clock.Now.AddMinutes(3), CancellationToken.None));
        }
    }
}

