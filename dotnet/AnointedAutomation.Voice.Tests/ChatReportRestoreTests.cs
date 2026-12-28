// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Tests for <see cref="ChatReport.Restore"/> and the public <see cref="ChatReportSummary"/> constructor.</summary>
    public sealed class ChatReportRestoreTests
    {
        private static readonly DateTimeOffset Created = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

        /// <summary>Changing the input arrays after Restore leaves the report unchanged.</summary>
        [Fact]
        public void Restore_CopiesArrays()
        {
            // Arrange
            byte[] messageId = ChatTestSupport.Fill(1, 16);
            byte[] commitment = ChatTestSupport.Fill(2, 32);
            byte[] stamp = ChatTestSupport.Fill(3, 32);
            byte[] key = ChatTestSupport.Fill(4, 32);
            byte[] message = ChatTestSupport.Fill(5, 10);
            ChatReport report = ChatReport.Restore("r1", "carol", new ChatMessageOrigin("alice", "device-a", messageId, 9), commitment, stamp, key, message, Created, ChatReportState.Open);

            // Act
            messageId[0] = 0xFF;
            commitment[0] = 0xFF;
            stamp[0] = 0xFF;
            key[0] = 0xFF;
            message[0] = 0xFF;

            // Assert
            AssertRestoredIdentity(report, "r1", "carol", "alice", "device-a");
            AssertRestoredArrays(
                report,
                ChatTestSupport.Fill(1, 16),
                9L,
                ChatTestSupport.Fill(2, 32),
                ChatTestSupport.Fill(3, 32));
            AssertRestoredRemaining(
                report,
                ChatTestSupport.Fill(4, 32),
                ChatTestSupport.Fill(5, 10),
                Created,
                ChatReportState.Open);
        }

        /// <summary>A blank id is refused.</summary>
        [Fact]
        public void Restore_EmptyId_Throws()
        {
            Assert.Throws<ArgumentException>(() => Build(string.Empty, 16, 32, 32, 32, Created, ChatReportState.Open));
        }

        /// <summary>The short overload copies a constructed report and adds the saved id, time and state.</summary>
        [Fact]
        public void Restore_FromContent_CopiesAndKeepsContentUnchanged()
        {
            // Arrange
            ChatReport content = new ChatReport("carol", new ChatMessageOrigin("alice", "device-a", ChatTestSupport.Fill(1, 16), 9), ChatTestSupport.Fill(2, 32), ChatTestSupport.Fill(3, 32), ChatTestSupport.Fill(4, 32), ChatTestSupport.Fill(5, 10));

            // Act
            ChatReport restored = ChatReport.Restore("r2", content, Created, ChatReportState.Resolved);

            // Assert
            Assert.NotSame(content, restored);
            Assert.Equal("r2", restored.Id);
            Assert.Equal(ChatReportState.Resolved, restored.State);
            Assert.Equal(Created, restored.CreatedUtc);
            Assert.Equal(string.Empty, content.Id);
            Assert.Equal(ChatReportState.Unknown, content.State);
            Assert.Equal(content.Message.ToArray(), restored.Message.ToArray());
            Assert.Throws<ArgumentException>(() => ChatReport.Restore("r3", new ChatReport("carol", new ChatMessageOrigin("alice", "device-a", ChatTestSupport.Fill(1, 15), 9), ChatTestSupport.Fill(2, 32), ChatTestSupport.Fill(3, 32), ChatTestSupport.Fill(4, 32), ChatTestSupport.Fill(5, 10)), Created, ChatReportState.Open));
        }

        /// <summary>A local time is refused.</summary>
        [Fact]
        public void Restore_LocalTime_Throws()
        {
            Assert.Throws<ArgumentException>(() => Build("r1", 16, 32, 32, 32, new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.FromHours(2)), ChatReportState.Open));
        }

        /// <summary>A report built with Restore equals the one InMemoryChatStore returns, field by field.</summary>
        [Fact]
        public async Task Restore_MatchesInMemoryStoreReport()
        {
            // Arrange
            InMemoryChatStore store = new InMemoryChatStore(new ChatRelayOptions());
            ChatReport submitted = new ChatReport("carol", new ChatMessageOrigin("alice", "device-a", ChatTestSupport.Fill(1, 16), 9), ChatTestSupport.Fill(2, 32), ChatTestSupport.Fill(3, 32), ChatTestSupport.Fill(4, 32), ChatTestSupport.Fill(5, 10));
            string id = await store.SubmitReportAsync(submitted, CancellationToken.None);
            ChatReport? stored = await store.GetReportAsync(id, CancellationToken.None);
            Assert.NotNull(stored);

            // Act
            ChatReport restored = ChatReport.Restore(stored.Id, stored.ReporterUserId, new ChatMessageOrigin(stored.SenderUserId, stored.SenderDeviceId, stored.MessageId.ToArray(), stored.ServerTimeMs), stored.Commitment.ToArray(), stored.Stamp.ToArray(), stored.FrankingKey.ToArray(), stored.Message.ToArray(), stored.CreatedUtc, stored.State);

            // Assert
            AssertSameReport(stored, restored);
            ChatReportSummary fromStore = Assert.Single(await store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None));
            ChatReportSummary fromRestore = new ChatReportSummary(restored);
            Assert.Equal(fromStore.Id, fromRestore.Id);
            Assert.Equal(fromStore.ReporterUserId, fromRestore.ReporterUserId);
            Assert.Equal(fromStore.SenderUserId, fromRestore.SenderUserId);
            Assert.Equal(fromStore.SenderDeviceId, fromRestore.SenderDeviceId);
            Assert.Equal(fromStore.MessageId.ToArray(), fromRestore.MessageId.ToArray());
            Assert.Equal(fromStore.ServerTimeMs, fromRestore.ServerTimeMs);
            Assert.Equal(fromStore.State, fromRestore.State);
            Assert.Equal(fromStore.CreatedUtc, fromRestore.CreatedUtc);
        }

        /// <summary>Every field survives a round trip.</summary>
        [Fact]
        public void Restore_RoundTripsEveryField()
        {
            // Act
            ChatReport report = Build("r1", 16, 32, 32, 32, Created, ChatReportState.Dismissed);

            // Assert
            AssertRestoredIdentity(report, "r1", "carol", "alice", "device-a");
            AssertRestoredArrays(
                report,
                ChatTestSupport.Fill(1, 16),
                9L,
                ChatTestSupport.Fill(2, 32),
                ChatTestSupport.Fill(3, 32));
            AssertRestoredRemaining(
                report,
                ChatTestSupport.Fill(4, 32),
                ChatTestSupport.Fill(5, 10),
                Created,
                ChatReportState.Dismissed);
        }

        /// <summary>An undefined state is refused.</summary>
        [Fact]
        public void Restore_UndefinedState_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("r1", 16, 32, 32, 32, Created, (ChatReportState)99));
        }

        /// <summary>Each wrong length is refused.</summary>
        [Theory]
        [InlineData(15, 32, 32, 32)]
        [InlineData(16, 31, 32, 32)]
        [InlineData(16, 32, 33, 32)]
        [InlineData(16, 32, 32, 0)]
        public void Restore_WrongLength_Throws(int messageIdLength, int commitmentLength, int stampLength, int keyLength)
        {
            Assert.Throws<ArgumentException>(() => Build("r1", messageIdLength, commitmentLength, stampLength, keyLength, Created, ChatReportState.Open));
        }

        /// <summary>The summary constructor refuses null.</summary>
        [Fact]
        public void Summary_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ChatReportSummary(null!));
        }

        private static void AssertRestoredArrays(
            ChatReport report,
            byte[] messageId,
            long serverTimeMs,
            byte[] commitment,
            byte[] stamp)
        {
            Assert.Equal(messageId, report.MessageId.ToArray());
            Assert.Equal(serverTimeMs, report.ServerTimeMs);
            Assert.Equal(commitment, report.Commitment.ToArray());
            Assert.Equal(stamp, report.Stamp.ToArray());
        }

        private static void AssertRestoredIdentity(
            ChatReport report,
            string id,
            string reporterUserId,
            string senderUserId,
            string senderDeviceId)
        {
            Assert.Equal(id, report.Id);
            Assert.Equal(reporterUserId, report.ReporterUserId);
            Assert.Equal(senderUserId, report.SenderUserId);
            Assert.Equal(senderDeviceId, report.SenderDeviceId);
        }

        private static void AssertRestoredRemaining(
            ChatReport report,
            byte[] frankingKey,
            byte[] message,
            DateTimeOffset createdUtc,
            ChatReportState state)
        {
            Assert.Equal(frankingKey, report.FrankingKey.ToArray());
            Assert.Equal(message, report.Message.ToArray());
            Assert.Equal(createdUtc, report.CreatedUtc);
            Assert.Equal(state, report.State);
        }

        private static void AssertSameReport(ChatReport expected, ChatReport actual)
        {
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.ReporterUserId, actual.ReporterUserId);
            Assert.Equal(expected.SenderUserId, actual.SenderUserId);
            Assert.Equal(expected.SenderDeviceId, actual.SenderDeviceId);
            Assert.Equal(expected.MessageId.ToArray(), actual.MessageId.ToArray());
            Assert.Equal(expected.ServerTimeMs, actual.ServerTimeMs);
            Assert.Equal(expected.Commitment.ToArray(), actual.Commitment.ToArray());
            Assert.Equal(expected.Stamp.ToArray(), actual.Stamp.ToArray());
            Assert.Equal(expected.FrankingKey.ToArray(), actual.FrankingKey.ToArray());
            Assert.Equal(expected.Message.ToArray(), actual.Message.ToArray());
            Assert.Equal(expected.CreatedUtc, actual.CreatedUtc);
            Assert.Equal(expected.State, actual.State);
        }

        private static ChatReport Build(string id, int messageIdLength, int commitmentLength, int stampLength, int keyLength, DateTimeOffset created, ChatReportState state)
        {
            return ChatReport.Restore(id, "carol", new ChatMessageOrigin("alice", "device-a", ChatTestSupport.Fill(1, messageIdLength), 9), ChatTestSupport.Fill(2, commitmentLength), ChatTestSupport.Fill(3, stampLength), ChatTestSupport.Fill(4, keyLength), ChatTestSupport.Fill(5, 10), created, state);
        }
    }
}
