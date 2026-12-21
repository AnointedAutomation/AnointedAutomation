// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Checks shutdown when relay loops stop in different orders.</summary>
    public sealed class RelayLifetimeTests
    {
        [Fact]
        public async Task Dispose_DuringAsyncStop_DoesNotRepeatCancellation()
        {
            using RelayLifetime lifetime = new RelayLifetime();
            int calls = 0;
            using CancellationTokenRegistration registration = lifetime.Token.Register(() => Interlocked.Increment(ref calls));

            Task stopping = lifetime.StopAsync();
            lifetime.Dispose();
            await stopping;
            await lifetime.StopAsync();

            Assert.Equal(1, calls);
            Assert.True(lifetime.Token.IsCancellationRequested);
        }

        [Fact]
        public async Task StopAsync_AfterParentStops_PreservesCancellationForLateReaders()
        {
            using CancellationTokenSource parent = new CancellationTokenSource();
            using RelayLifetime lifetime = new RelayLifetime(parent.Token);
            await parent.CancelAsync();
            await lifetime.StopAsync();

            using CancellationTokenSource reader = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            Assert.True(reader.IsCancellationRequested);
        }
    }
}
