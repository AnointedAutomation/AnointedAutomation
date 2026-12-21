// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Proves the in-memory chat store honours the bundle, queue and report rules the relay depends on.</summary>
    public sealed class InMemoryChatStoreTests
    {

        /// <summary>Proves an acknowledgement removes only the acknowledged message.</summary>
        [Fact]
        public async Task Acknowledge_OneMessage_RemovesOnlyThatMessage()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ChatQueuedMessage first = Message(1, now);
            ChatQueuedMessage second = Message(2, now);
            await store.EnqueueAsync("device", first, CancellationToken.None);
            await store.EnqueueAsync("device", second, CancellationToken.None);

            // Act
            await store.AcknowledgeAsync("device", first.MessageId, CancellationToken.None);
            IReadOnlyList<ChatQueuedMessage> left = await store.PeekQueueAsync("device", 10, CancellationToken.None);

            // Assert
            Assert.Single(left);
            Assert.True(left[0].MessageId.Span.SequenceEqual(second.MessageId.Span));
        }

        /// <summary>Proves the capacity check accounts for every message a fan-out would queue for one device.</summary>
        [Fact]
        public async Task CanEnqueue_PlanAboveRemainingSpace_ReturnsFalse()
        {
            // Arrange
            ChatRelayOptions options = Options();
            options.MaxQueuedPerDevice = 2;
            InMemoryChatStore store = new InMemoryChatStore(options);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await store.EnqueueAsync("device", Message(1, now), CancellationToken.None);

            // Act
            bool roomForOne = await store.CanEnqueueAsync("device", 1, CancellationToken.None);
            bool roomForTwo = await store.CanEnqueueAsync("device", 2, CancellationToken.None);

            // Assert
            Assert.True(roomForOne);
            Assert.False(roomForTwo);
        }

        /// <summary>Proves one hundred concurrent fetches never claim the same one-time prekey twice.</summary>
        [Fact]
        public async Task ClaimBundles_HundredConcurrentFetches_ReturnsUniquePrekeys()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            await store.PublishBundleAsync("user", "device", Bundle(1, 100), CancellationToken.None);
            Task<IReadOnlyList<ChatDeviceBundle>>[] fetches = new Task<IReadOnlyList<ChatDeviceBundle>>[100];
            for (int index = 0; index < fetches.Length; index++)
            {
                fetches[index] = store.ClaimBundlesAsync("user", CancellationToken.None);
            }

            // Act
            IReadOnlyList<ChatDeviceBundle>[] results = await Task.WhenAll(fetches);
            List<uint> ids = new List<uint>();
            foreach (IReadOnlyList<ChatDeviceBundle> result in results)
            {
                uint? claimedId = result[0].OneTimePrekeyId;
                if (claimedId.HasValue)
                {
                    ids.Add(claimedId.Value);
                }
            }

            // Assert
            Assert.Equal(100, ids.Distinct().Count());
        }

        /// <summary>Proves each fetch claims a different one-time prekey and the fourth fetch has none.</summary>
        [Fact]
        public async Task ClaimBundles_ThreePrekeys_ReturnsEachOnceThenNone()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            await store.PublishBundleAsync("user", "device", Bundle(1, 3), CancellationToken.None);
            List<uint> claimed = new List<uint>();

            // Act
            for (int fetch = 0; fetch < 3; fetch++)
            {
                IReadOnlyList<ChatDeviceBundle> bundles = await store.ClaimBundlesAsync("user", CancellationToken.None);
                uint? claimedId = bundles[0].OneTimePrekeyId;
                if (claimedId.HasValue)
                {
                    claimed.Add(claimedId.Value);
                }
            }

            IReadOnlyList<ChatDeviceBundle> empty = await store.ClaimBundlesAsync("user", CancellationToken.None);

            // Assert
            Assert.Equal(3, claimed.Distinct().Count());
            Assert.Null(empty[0].OneTimePrekeyId);
        }

        /// <summary>Proves a queue over its per-device cap returns QueueFull instead of growing.</summary>
        [Fact]
        public async Task Enqueue_AboveCap_ReturnsQueueFull()
        {
            // Arrange
            ChatRelayOptions options = Options();
            options.MaxQueuedPerDevice = 2;
            InMemoryChatStore store = new InMemoryChatStore(options);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await store.EnqueueAsync("device", Message(1, now), CancellationToken.None);
            await store.EnqueueAsync("device", Message(2, now), CancellationToken.None);

            // Act
            ChatStatus status = await store.EnqueueAsync("device", Message(3, now), CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.QueueFull, status);
        }

        /// <summary>Proves a queued message older than the time to live is dropped when the queue is read.</summary>
        [Fact]
        public async Task PeekQueue_ExpiredMessage_IsNotReturned()
        {
            // Arrange
            ChatRelayOptions options = Options();
            options.QueueTimeToLive = TimeSpan.FromMinutes(5);
            TestClock clock = new TestClock();
            InMemoryChatStore store = new InMemoryChatStore(options, clock);
            await store.EnqueueAsync("device", Message(1, 0), CancellationToken.None);
            clock.Advance(TimeSpan.FromMinutes(6));

            // Act
            IReadOnlyList<ChatQueuedMessage> messages = await store.PeekQueueAsync("device", 10, CancellationToken.None);

            // Assert
            Assert.Empty(messages);
        }

        /// <summary>Proves a second publish with another identity key for the same device is rejected.</summary>
        [Fact]
        public async Task PublishBundle_DifferentIdentitySameDevice_ReturnsIdentityMismatch()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            await store.PublishBundleAsync("user", "device", Bundle(1, 0), CancellationToken.None);

            // Act
            ChatStatus status = await store.PublishBundleAsync("user", "device", Bundle(2, 0), CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.IdentityMismatch, status);
        }

        /// <summary>Proves a published device is found by its device id under the publishing user.</summary>
        [Fact]
        public async Task PublishBundle_FirstPublish_StoresDeviceUnderUser()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);

            // Act
            ChatStatus status = await store.PublishBundleAsync("user", "device", Bundle(1, 0), CancellationToken.None);
            string? owner = await store.FindUserOfDeviceAsync("device", CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.Ok, status);
            Assert.Equal("user", owner);
        }

        /// <summary>Proves a user's seventeenth device is rejected at the default cap of sixteen.</summary>
        [Fact]
        public async Task PublishBundle_SeventeenthDevice_ReturnsTooManyRecipients()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            for (int index = 0; index < options.MaxDevicesPerUser; index++)
            {
                ChatStatus published = await store.PublishBundleAsync("user", "device" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), Bundle((byte)(index + 1), 0), CancellationToken.None);
                Assert.Equal(ChatStatus.Ok, published);
            }

            // Act
            ChatStatus status = await store.PublishBundleAsync("user", "device16", Bundle(50, 0), CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.TooManyRecipients, status);
        }

        /// <summary>Proves resolving a report moves it out of the open queue.</summary>
        [Fact]
        public async Task ResolveReport_ExistingReport_MovesItOutOfOpen()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);
            string id = await store.SubmitReportAsync(Report("reporter", "message-b"), CancellationToken.None);

            // Act
            bool resolved = await store.ResolveReportAsync(id, ChatReportState.Resolved, "owner", "actioned", CancellationToken.None);
            IReadOnlyList<ChatReportSummary> open = await store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None);
            ChatReport? report = await store.GetReportAsync(id, CancellationToken.None);

            // Assert
            Assert.True(resolved);
            Assert.Empty(open);
            Assert.Equal(ChatReportState.Resolved, report!.State);
        }

        /// <summary>Proves the same reporter and message id returns the existing report id and stores one row.</summary>
        [Fact]
        public async Task SubmitReport_SameReporterAndMessage_ReturnsExistingId()
        {
            // Arrange
            ChatRelayOptions options = Options();
            InMemoryChatStore store = new InMemoryChatStore(options);

            // Act
            string first = await store.SubmitReportAsync(Report("reporter", "message-a"), CancellationToken.None);
            string second = await store.SubmitReportAsync(Report("reporter", "message-a"), CancellationToken.None);
            IReadOnlyList<ChatReportSummary> open = await store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None);

            // Assert
            Assert.Equal(first, second);
            Assert.Single(open);
        }

        private static ChatBundle Bundle(byte identity, int prekeys)
        {
            List<uint> ids = new List<uint>(prekeys);
            List<byte[]> keys = new List<byte[]>(prekeys);
            for (int index = 0; index < prekeys; index++)
            {
                ids.Add((uint)(index + 1));
                keys.Add(Fill((byte)(index + 100)));
            }

            return new ChatBundle(Fill(identity), 7, 3, Fill(9), Fill(10), ids, keys);
        }

        private static byte[] Fill(byte value)
        {
            byte[] bytes = new byte[32];
            for (int index = 0; index < bytes.Length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static ChatQueuedMessage Message(byte id, long serverTimeMs)
        {
            byte[] messageId = new byte[16];
            messageId[0] = id;
            return new ChatQueuedMessage(messageId, "sender", "sender-device", serverTimeMs, Fill(1), Fill(2), new byte[] { id, 2, 3 });
        }
        private static ChatRelayOptions Options()
        {
            ChatRelayOptions options = new ChatRelayOptions();
            options.Port = 0;
            options.FrankingServerKey = new byte[32];
            return options;
        }

        private static ChatReport Report(string reporter, string messageId)
        {
            byte[] id = new byte[16];
            byte[] text = System.Text.Encoding.ASCII.GetBytes(messageId);
            Array.Copy(text, id, Math.Min(text.Length, id.Length));
            return new ChatReport(reporter, new ChatMessageOrigin("sender", "sender-device", id, 1), Fill(3), Fill(4), Fill(5), new byte[] { 1 });
        }

        private sealed class TestClock : TimeProvider
        {
            private DateTimeOffset _now = DateTimeOffset.UnixEpoch;

            public override DateTimeOffset GetUtcNow()
            {
                return _now;
            }

            internal void Advance(TimeSpan by)
            {
                _now = _now.Add(by);
            }
        }
    }
}
