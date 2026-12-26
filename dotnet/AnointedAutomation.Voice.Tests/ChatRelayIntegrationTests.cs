// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end over loopback TLS: authentication, bundles, fan-out, offline queues, limits, franking and reports.</summary>
    public sealed class ChatRelayIntegrationTests : IAsyncLifetime
    {
        private static readonly X509Certificate2 Certificate = ChatTestSupport.CreateCertificate();
        private static readonly RemoteCertificateValidationCallback Pin = ChatTestSupport.Pin(Certificate);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-test-token-secret-0123456789ab");
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly ChatRelayOptions _options;
        private readonly ChatRelayServer _server;
        private readonly InMemoryChatStore _store;
        private byte _seed;

        public ChatRelayIntegrationTests()
        {
            _options = new ChatRelayOptions();
            _options.Port = 0;
            _options.PreAuthTimeout = TimeSpan.FromSeconds(5);
            _options.IdleTimeout = TimeSpan.FromSeconds(30);
            _options.WriteTimeout = TimeSpan.FromSeconds(5);
            _options.MaxConnectionsPerAddress = 500;
            _options.FrankingServerKey = ChatTestSupport.Fill(0x77, 32);
            _store = new InMemoryChatStore(_options);
            _server = new ChatRelayServer(_options, Certificate, new VoiceTokenValidator(TokenSecret), _store);
            _server.Start();
        }

        /// <summary>Proves a second socket for the same user and device closes the first with Replaced.</summary>
        [Fact]
        public async Task Connect_SameUserAndDeviceTwice_ClosesFirstWithReplaced()
        {
            // Arrange
            using ChatTestClient first = await ConnectAsync("alice", "device-a");

            // Act
            using ChatTestClient second = await ConnectAsync("alice", "device-a");
            ChatFrame frame = await first.ReceiveAsync(Timeout);

            // Assert
            Assert.Equal(ChatFrameType.Closing, frame.Type);
            Assert.Equal(VoiceCloseReason.Replaced, (VoiceCloseReason)frame.Payload[0]);
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        /// <summary>Proves three fetches claim three different one-time prekeys and the fourth has none.</summary>
        [Fact]
        public async Task FetchBundle_ThreePrekeys_ReturnsEachOnceThenNone()
        {
            // Arrange
            using ChatTestClient publisher = await ConnectAsync("alice", "device-a");
            await PublishAsync(publisher, 3);
            using ChatTestClient fetcher = await ConnectAsync("bob", "device-b");
            List<uint> claimed = new List<uint>();

            // Act
            for (int fetch = 0; fetch < 3; fetch++)
            {
                IReadOnlyList<ChatDeviceBundle> devices = await FetchAsync(fetcher, "alice");
                uint? otp = devices[0].OneTimePrekeyId;
                if (otp.HasValue)
                {
                    claimed.Add(otp.Value);
                }
            }

            IReadOnlyList<ChatDeviceBundle> empty = await FetchAsync(fetcher, "alice");

            // Assert
            Assert.Equal(3, claimed.Distinct().Count());
            Assert.Null(empty[0].OneTimePrekeyId);
        }

        /// <summary>Proves a malformed token closes with AuthFailed and counts exactly one auth failure.</summary>
        [Fact]
        public async Task Hello_BadToken_ClosesWithAuthFailedAndCountsOneFailure()
        {
            // Arrange
            using ChatTestClient client = await ChatTestClient.OpenAsync(_server.LocalPort, Pin, Timeout);

            // Act
            await client.SendAsync(ChatFrameType.Hello, Encoding.ASCII.GetBytes("not-a-token"), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);

            // Assert
            Assert.Equal(ChatFrameType.Closing, frame.Type);
            Assert.Equal(VoiceCloseReason.AuthFailed, (VoiceCloseReason)frame.Payload[0]);
            Assert.Equal(1L, _server.Metrics.AuthFailures);
        }

        /// <summary>Proves an expired token closes with AuthFailed and counts exactly one auth failure.</summary>
        [Fact]
        public async Task Hello_ExpiredToken_ClosesWithAuthFailedAndCountsOneFailure()
        {
            // Arrange
            string token = _issuer.Issue("late", "device-late", DateTimeOffset.UtcNow.AddMinutes(-10), TimeSpan.FromMinutes(5));
            using ChatTestClient client = await ChatTestClient.OpenAsync(_server.LocalPort, Pin, Timeout);

            // Act
            await client.SendAsync(ChatFrameType.Hello, Encoding.ASCII.GetBytes(token), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);

            // Assert
            Assert.Equal(ChatFrameType.Closing, frame.Type);
            Assert.Equal(VoiceCloseReason.AuthFailed, (VoiceCloseReason)frame.Payload[0]);
            Assert.Equal(1L, _server.Metrics.AuthFailures);
        }

        /// <summary>Proves a connection that sends no Hello before the pre-auth timeout closes with AuthTimeout and counts once.</summary>
        [Fact]
        public async Task Hello_MissingBeforePreAuthTimeout_ClosesWithAuthTimeout()
        {
            // Arrange
            ChatRelayOptions limited = new ChatRelayOptions();
            limited.Port = 0;
            limited.PreAuthTimeout = TimeSpan.FromSeconds(1);
            limited.IdleTimeout = TimeSpan.FromSeconds(30);
            limited.WriteTimeout = TimeSpan.FromSeconds(5);
            limited.MaxConnectionsPerAddress = 500;
            limited.FrankingServerKey = ChatTestSupport.Fill(0x7A, 32);
            InMemoryChatStore store = new InMemoryChatStore(limited);
            using ChatRelayServer relay = new ChatRelayServer(limited, Certificate, new VoiceTokenValidator(TokenSecret), store);
            relay.Start();
            try
            {
                using ChatTestClient client = await ChatTestClient.OpenAsync(relay.LocalPort, Pin, Timeout);

                // Act
                ChatFrame frame = await client.ReceiveAsync(TimeSpan.FromSeconds(4));

                // Assert
                Assert.Equal(ChatFrameType.Closing, frame.Type);
                Assert.Equal(VoiceCloseReason.AuthTimeout, (VoiceCloseReason)frame.Payload[0]);
                Assert.Equal(1L, relay.Metrics.AuthFailures);
            }
            finally
            {
                await relay.StopAsync();
            }
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>Proves a second publish with another identity key for the same device returns IdentityMismatch.</summary>
        [Fact]
        public async Task PublishBundle_DifferentIdentitySameDevice_ReturnsIdentityMismatch()
        {
            // Arrange
            using ChatTestClient client = await ConnectAsync("alice", "device-a");
            await PublishAsync(client, 4, 0);

            // Act
            ChatStatus status = await PublishAsync(client, 5, 0);

            // Assert
            Assert.Equal(ChatStatus.IdentityMismatch, status);
        }

        /// <summary>Proves a bundle whose signed prekey signature has one flipped bit returns BadSignature.</summary>
        [Fact]
        public async Task PublishBundle_FlippedSignatureBit_ReturnsBadSignature()
        {
            // Arrange
            using ChatTestClient client = await ConnectAsync("alice", "device-a");
            byte[] payload = ChatTestSupport.BundlePayload(3, 0);
            payload[72] ^= 0x01;

            // Act
            await client.SendAsync(ChatFrameType.PublishBundle, payload, Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);

            // Assert
            Assert.Equal(ChatStatus.BadSignature, (ChatStatus)frame.Payload[0]);
        }

        /// <summary>Proves a bundle with 101 one-time prekeys returns TooLarge at the default cap of 100.</summary>
        [Fact]
        public async Task PublishBundle_OneHundredOnePrekeys_ReturnsTooLarge()
        {
            // Arrange
            using ChatTestClient client = await ConnectAsync("alice", "device-a");

            // Act
            ChatStatus status = await PublishAsync(client, 101);

            // Assert
            Assert.Equal(ChatStatus.TooLarge, status);
        }

        /// <summary>Proves a user's seventeenth device returns TooManyRecipients at the default cap of sixteen.</summary>
        [Fact]
        public async Task PublishBundle_SeventeenthDevice_ReturnsTooManyRecipients()
        {
            // Arrange
            List<ChatTestClient> clients = new List<ChatTestClient>();
            try
            {
                for (int index = 0; index < 16; index++)
                {
                    ChatTestClient client = await ConnectAsync("alice", "device-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    clients.Add(client);
                    ChatStatus published = await PublishAsync(client, 0);
                    Assert.Equal(ChatStatus.Ok, published);
                }

                // Act
                ChatTestClient seventeenth = await ConnectAsync("alice", "device-16");
                clients.Add(seventeenth);
                ChatStatus status = await PublishAsync(seventeenth, 0);

                // Assert
                Assert.Equal(ChatStatus.TooManyRecipients, status);
            }
            finally
            {
                foreach (ChatTestClient client in clients)
                {
                    await client.DisposeAsync();
                }
            }
        }

        /// <summary>Proves a correctly signed bundle is published with Ok.</summary>
        [Fact]
        public async Task PublishBundle_ValidSignature_ReturnsOk()
        {
            // Arrange
            using ChatTestClient client = await ConnectAsync("alice", "device-a");

            // Act
            ChatStatus status = await PublishAsync(client, 0);

            // Assert
            Assert.Equal(ChatStatus.Ok, status);
        }

        /// <summary>Proves altering any report field returns InvalidReport and stores nothing.</summary>
        [Fact]
        public async Task Report_AlteredField_ReturnsInvalidReportAndStoresNothing()
        {
            // Arrange
            using ChatTestClient receiver = await ConnectAsync("bob", "device-b");
            await PublishAsync(receiver, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] message = Encoding.ASCII.GetBytes("tamper target");
            byte[] commitment = ChatTestSupport.Frank(message, out byte[] frankingKey);
            byte[] messageId = Id(8);
            await sender.SendAsync(ChatFrameType.Send, ChatTestSupport.SendPayload(messageId, commitment, new[] { "device-b" }, message), Timeout);
            await sender.ReceiveAsync(Timeout);
            ChatQueuedMessage delivered = await ReceiveDeliverAsync(receiver);
            ChatReport baseline = ChatTestSupport.ReportFrom(delivered, "bob", frankingKey, message);
            List<ChatStatus> statuses = new List<ChatStatus>();

            // Act
            string[] fields = new[] { "id", "user", "device", "time", "commitment", "stamp", "key", "message" };
            foreach (string field in fields)
            {
                statuses.Add(await SendReportAsync(receiver, Altered(baseline, field)));
            }

            IReadOnlyList<ChatReportSummary> open = await _store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None);

            // Assert
            Assert.All(statuses, status => Assert.Equal(ChatStatus.InvalidReport, status));
            Assert.Empty(open);
        }

        /// <summary>Proves submitting the same report twice leaves one report.</summary>
        [Fact]
        public async Task Report_SameReportTwice_LeavesOneReport()
        {
            // Arrange
            using ChatTestClient receiver = await ConnectAsync("bob", "device-b");
            await PublishAsync(receiver, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] message = Encoding.ASCII.GetBytes("duplicate");
            byte[] commitment = ChatTestSupport.Frank(message, out byte[] frankingKey);
            byte[] messageId = Id(9);
            await sender.SendAsync(ChatFrameType.Send, ChatTestSupport.SendPayload(messageId, commitment, new[] { "device-b" }, message), Timeout);
            await sender.ReceiveAsync(Timeout);
            ChatQueuedMessage delivered = await ReceiveDeliverAsync(receiver);
            ChatReport report = ChatTestSupport.ReportFrom(delivered, "bob", frankingKey, message);

            // Act
            ChatStatus first = await SendReportAsync(receiver, report);
            ChatStatus second = await SendReportAsync(receiver, report);
            IReadOnlyList<ChatReportSummary> open = await _store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.Ok, first);
            Assert.Equal(ChatStatus.Ok, second);
            Assert.Single(open);
        }

        /// <summary>Proves a report releasing a 60001 byte message returns TooLarge.</summary>
        [Fact]
        public async Task Report_SixtyThousandAndOneByteMessage_ReturnsTooLarge()
        {
            // Arrange
            using ChatTestClient reporter = await ConnectAsync("carol", "device-c");
            byte[] message = new byte[60001];
            ChatReport report = new ChatReport("carol", new ChatMessageOrigin("sender", "sender-device", Id(10), 1), Commitment(1), Commitment(2), Commitment(3), message);

            // Act
            ChatStatus status = await SendReportAsync(reporter, report);

            // Assert
            Assert.Equal(ChatStatus.TooLarge, status);
        }

        /// <summary>Proves the twenty-first report from one user in one hour returns RateLimited.</summary>
        [Fact]
        public async Task Report_TwentyOneInOneHour_ReturnsRateLimitedOnLast()
        {
            // Arrange
            using ChatTestClient reporter = await ConnectAsync("carol", "device-c");
            ChatStatus last = ChatStatus.Unknown;

            // Act
            for (int index = 0; index < 21; index++)
            {
                byte[] messageId = new byte[16];
                messageId[0] = (byte)index;
                byte[] message = Encoding.ASCII.GetBytes("report " + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                byte[] commitment = ChatTestSupport.Frank(message, out byte[] key);
                long serverTimeMs = 1700000000000 + index;
                byte[] stamp = MessageFranking.ServerStamp(_options.FrankingServerKey, commitment, "sender", "sender-device", messageId, serverTimeMs);
                ChatReport report = new ChatReport("carol", new ChatMessageOrigin("sender", "sender-device", messageId, serverTimeMs), commitment, stamp, key, message);
                last = await SendReportAsync(reporter, report);
            }

            // Assert
            Assert.Equal(ChatStatus.RateLimited, last);
        }

        /// <summary>Proves a verified report is stored once as Open with the authenticated reporter.</summary>
        [Fact]
        public async Task Report_ValidReport_StoresOneOpenReportForAuthenticatedReporter()
        {
            // Arrange
            using ChatTestClient receiver = await ConnectAsync("bob", "device-b");
            await PublishAsync(receiver, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] message = Encoding.ASCII.GetBytes("report me");
            byte[] commitment = ChatTestSupport.Frank(message, out byte[] frankingKey);
            byte[] messageId = Id(7);
            await sender.SendAsync(ChatFrameType.Send, ChatTestSupport.SendPayload(messageId, commitment, new[] { "device-b" }, message), Timeout);
            await sender.ReceiveAsync(Timeout);
            ChatQueuedMessage delivered = await ReceiveDeliverAsync(receiver);

            // Act
            ChatStatus status = await SendReportAsync(receiver, ChatTestSupport.ReportFrom(delivered, "bob", frankingKey, message));
            IReadOnlyList<ChatReportSummary> open = await _store.ListReportsAsync(ChatReportState.Open, null, 10, CancellationToken.None);

            // Assert
            Assert.Equal(ChatStatus.Ok, status);
            Assert.Single(open);
            Assert.Equal("bob", open[0].ReporterUserId);
        }

        /// <summary>Proves an offline recipient receives the queued message after connecting, again after a reconnect, and never after an Ack.</summary>
        [Fact]
        public async Task Send_OfflineDevice_RepeatsUntilAcknowledged()
        {
            // Arrange
            using ChatTestClient publisher = await ConnectAsync("bob", "device-b");
            await PublishAsync(publisher, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] messageId = Id(2);
            ChatStatus status = await SendAsync(sender, messageId, new[] { "device-b" }, new byte[] { 1, 2, 3, 4 });

            // Act
            using ChatTestClient firstConnect = await ConnectAsync("bob", "device-b");
            ChatQueuedMessage first = await ReceiveDeliverAsync(firstConnect);
            await firstConnect.DisposeAsync();
            using ChatTestClient secondConnect = await ConnectAsync("bob", "device-b");
            ChatQueuedMessage second = await ReceiveDeliverAsync(secondConnect);
            await secondConnect.SendAsync(ChatFrameType.Ack, messageId, Timeout);
            for (int poll = 0; poll < 50 && (await _store.PeekQueueAsync("device-b", 10, CancellationToken.None)).Count > 0; poll++)
            {
                await Task.Delay(20);
            }

            await secondConnect.DisposeAsync();
            using ChatTestClient thirdConnect = await ConnectAsync("bob", "device-b");

            // Assert
            Assert.Equal(ChatStatus.Ok, status);
            Assert.True(first.MessageId.Span.SequenceEqual(messageId));
            Assert.True(second.MessageId.Span.SequenceEqual(messageId));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => thirdConnect.ReceiveAsync(TimeSpan.FromMilliseconds(700)));
        }

        /// <summary>Proves a message to a full per-device queue returns QueueFull.</summary>
        [Fact]
        public async Task Send_RecipientQueueFull_ReturnsQueueFull()
        {
            // Arrange
            ChatRelayOptions limited = new ChatRelayOptions();
            limited.Port = 0;
            limited.PreAuthTimeout = TimeSpan.FromSeconds(2);
            limited.MaxQueuedPerDevice = 1;
            limited.SendsPerSecond = 1000;
            limited.SendBurst = 100;
            limited.MaxConnectionsPerAddress = 100;
            limited.FrankingServerKey = ChatTestSupport.Fill(0x78, 32);
            InMemoryChatStore store = new InMemoryChatStore(limited);
            using ChatRelayServer relay = new ChatRelayServer(limited, Certificate, new VoiceTokenValidator(TokenSecret), store);
            relay.Start();
            try
            {
                using ChatTestClient receiver = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("bob", "device-b"), Pin, Timeout);
                Assert.Equal(ChatStatus.Ok, await PublishAsync(receiver, 0));
                using ChatTestClient sender = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("alice", "device-a"), Pin, Timeout);
                Assert.Equal(ChatStatus.Ok, await SendAsync(sender, Id(11), new[] { "device-b" }, new byte[] { 1 }));

                // Act
                ChatStatus status = await SendAsync(sender, Id(12), new[] { "device-b" }, new byte[] { 2 });

                // Assert
                Assert.Equal(ChatStatus.QueueFull, status);
            }
            finally
            {
                await relay.StopAsync();
            }
        }

        /// <summary>Proves a fan-out whose later recipient queue is full queues nothing for the earlier recipients.</summary>
        [Fact]
        public async Task Send_SecondRecipientQueueFull_QueuesNothingForEarlierRecipients()
        {
            // Arrange
            ChatRelayOptions limited = new ChatRelayOptions();
            limited.Port = 0;
            limited.PreAuthTimeout = TimeSpan.FromSeconds(2);
            limited.MaxQueuedPerDevice = 1;
            limited.SendsPerSecond = 1000;
            limited.SendBurst = 100;
            limited.MaxConnectionsPerAddress = 100;
            limited.FrankingServerKey = ChatTestSupport.Fill(0x79, 32);
            InMemoryChatStore store = new InMemoryChatStore(limited);
            using ChatRelayServer relay = new ChatRelayServer(limited, Certificate, new VoiceTokenValidator(TokenSecret), store);
            relay.Start();
            try
            {
                using ChatTestClient aliceDevice = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("alice", "device-a"), Pin, Timeout);
                using ChatTestClient bobDevice = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("bob", "device-b"), Pin, Timeout);
                Assert.Equal(ChatStatus.Ok, await PublishAsync(aliceDevice, 0));
                Assert.Equal(ChatStatus.Ok, await PublishAsync(bobDevice, 0));
                using ChatTestClient sender = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("carol", "device-c"), Pin, Timeout);
                Assert.Equal(ChatStatus.Ok, await SendAsync(sender, Id(13), new[] { "device-b" }, new byte[] { 1 }));

                // Act
                ChatStatus status = await SendAsync(sender, Id(14), new[] { "device-a", "device-b" }, new byte[] { 2 });
                IReadOnlyList<ChatQueuedMessage> aliceQueue = await store.PeekQueueAsync("device-a", 10, CancellationToken.None);

                // Assert
                Assert.Equal(ChatStatus.QueueFull, status);
                Assert.Empty(aliceQueue);
            }
            finally
            {
                await relay.StopAsync();
            }
        }

        /// <summary>Proves a send to seventeen recipients returns TooManyRecipients.</summary>
        [Fact]
        public async Task Send_SeventeenRecipients_ReturnsTooManyRecipients()
        {
            // Arrange
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            string[] recipients = new string[17];
            for (int index = 0; index < recipients.Length; index++)
            {
                recipients[index] = "device-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            // Act
            ChatStatus status = await SendAsync(sender, Id(3), recipients, new byte[] { 1 });

            // Assert
            Assert.Equal(ChatStatus.TooManyRecipients, status);
        }

        /// <summary>Proves an envelope of 60001 bytes returns TooLarge.</summary>
        [Fact]
        public async Task Send_SixtyThousandAndOneByteEnvelope_ReturnsTooLarge()
        {
            // Arrange
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");

            // Act
            ChatStatus status = await SendAsync(sender, Id(4), new[] { "device-b" }, new byte[60001]);

            // Assert
            Assert.Equal(ChatStatus.TooLarge, status);
        }

        /// <summary>Proves the twenty-first send in under a second returns RateLimited with a burst of twenty.</summary>
        [Fact]
        public async Task Send_TwentyOneInUnderOneSecond_ReturnsRateLimited()
        {
            // Arrange
            ChatRelayOptions limited = new ChatRelayOptions();
            limited.Port = 0;
            limited.PreAuthTimeout = TimeSpan.FromSeconds(5);
            limited.IdleTimeout = TimeSpan.FromSeconds(30);
            limited.WriteTimeout = TimeSpan.FromSeconds(5);
            limited.MaxConnectionsPerAddress = 100;
            limited.SendsPerSecond = 5;
            limited.SendBurst = 20;
            limited.FrankingServerKey = ChatTestSupport.Fill(0x7B, 32);
            InMemoryChatStore store = new InMemoryChatStore(limited);
            using ChatRelayServer relay = new ChatRelayServer(limited, Certificate, new VoiceTokenValidator(TokenSecret), store, () => 0L);
            relay.Start();
            try
            {
                using ChatTestClient receiver = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("bob", "device-b"), Pin, Timeout);
                await PublishAsync(receiver, 0);
                using ChatTestClient sender = await ChatTestClient.ConnectAsync(relay.LocalPort, Token("alice", "device-a"), Pin, Timeout);
                ChatStatus last = ChatStatus.Unknown;

                // Act
                for (int index = 0; index < 21; index++)
                {
                    byte[] messageId = new byte[16];
                    messageId[0] = (byte)index;
                    last = await SendAsync(sender, messageId, new[] { "device-b" }, new byte[] { 1 });
                }

                // Assert
                Assert.Equal(ChatStatus.RateLimited, last);
            }
            finally
            {
                await relay.StopAsync();
            }
        }

        /// <summary>Proves a send reaches two online devices with the exact envelope and the authenticated sender ids.</summary>
        [Fact]
        public async Task Send_TwoOnlineDevices_DeliversExactEnvelopeAndAuthenticatedSender()
        {
            // Arrange
            using ChatTestClient first = await ConnectAsync("bob", "device-b1");
            using ChatTestClient second = await ConnectAsync("bob", "device-b2");
            await PublishAsync(first, 0);
            await PublishAsync(second, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] envelope = ChatTestSupport.Fill(0xAB, 1000);
            byte[] messageId = Id(1);

            // Act
            ChatStatus status = await SendAsync(sender, messageId, new[] { "device-b1", "device-b2" }, envelope);
            ChatQueuedMessage toFirst = await ReceiveDeliverAsync(first);
            ChatQueuedMessage toSecond = await ReceiveDeliverAsync(second);

            // Assert
            Assert.Equal(ChatStatus.Ok, status);
            Assert.Equal(envelope, toFirst.Envelope.ToArray());
            Assert.Equal(envelope, toSecond.Envelope.ToArray());
            Assert.Equal("alice", toFirst.SenderUserId);
            Assert.Equal("device-a", toFirst.SenderDeviceId);
            Assert.True(toFirst.MessageId.Span.SequenceEqual(messageId));
        }

        /// <summary>Proves an unknown device id returns UnknownRecipient and the other recipient gets nothing.</summary>
        [Fact]
        public async Task Send_UnknownDeviceAmongRecipients_ReturnsUnknownRecipientAndDeliversNothing()
        {
            // Arrange
            using ChatTestClient known = await ConnectAsync("bob", "device-b");
            await PublishAsync(known, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");

            // Act
            ChatStatus status = await SendAsync(sender, Id(5), new[] { "device-b", "device-missing" }, new byte[] { 7 });

            // Assert
            Assert.Equal(ChatStatus.UnknownRecipient, status);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => known.ReceiveAsync(TimeSpan.FromMilliseconds(700)));
        }

        /// <summary>Proves a send stamps the delivered commitment with the relay stamp recomputed from the nine franking fields.</summary>
        [Fact]
        public async Task Send_ValidCommitment_DeliversMatchingStamp()
        {
            // Arrange
            using ChatTestClient receiver = await ConnectAsync("bob", "device-b");
            await PublishAsync(receiver, 0);
            using ChatTestClient sender = await ConnectAsync("alice", "device-a");
            byte[] message = Encoding.ASCII.GetBytes("a reported message");
            byte[] commitment = ChatTestSupport.Frank(message, out _);
            byte[] messageId = Id(6);
            await sender.SendAsync(ChatFrameType.Send, ChatTestSupport.SendPayload(messageId, commitment, new[] { "device-b" }, message), Timeout);
            ChatFrame result = await sender.ReceiveAsync(Timeout);

            // Act
            ChatQueuedMessage delivered = await ReceiveDeliverAsync(receiver);
            byte[] expectedStamp = MessageFranking.ServerStamp(_options.FrankingServerKey, commitment, "alice", "device-a", messageId, delivered.ServerTimeMs);

            // Assert
            Assert.Equal(ChatStatus.Ok, (ChatStatus)result.Payload[16]);
            Assert.Equal(commitment, delivered.Commitment.ToArray());
            Assert.Equal(expectedStamp, delivered.Stamp.ToArray());
        }

        private static ChatReport Altered(ChatReport report, string field)
        {
            byte[] messageId = report.MessageId.ToArray();
            string senderUserId = report.SenderUserId;
            string senderDeviceId = report.SenderDeviceId;
            long serverTimeMs = report.ServerTimeMs;
            byte[] commitment = report.Commitment.ToArray();
            byte[] stamp = report.Stamp.ToArray();
            byte[] key = report.FrankingKey.ToArray();
            byte[] message = report.Message.ToArray();
            switch (field)
            {
                case "id":
                    messageId[0] ^= 0x01;
                    break;
                case "user":
                    senderUserId = "mallory";
                    break;
                case "device":
                    senderDeviceId = "device-x";
                    break;
                case "time":
                    serverTimeMs++;
                    break;
                case "commitment":
                    commitment[0] ^= 0x01;
                    break;
                case "stamp":
                    stamp[0] ^= 0x01;
                    break;
                case "key":
                    key[0] ^= 0x01;
                    break;
                case "message":
                    message[0] ^= 0x01;
                    break;
            }

            return new ChatReport(report.ReporterUserId, new ChatMessageOrigin(senderUserId, senderDeviceId, messageId, serverTimeMs), commitment, stamp, key, message);
        }

        private static byte[] Commitment(byte fill)
        {
            return ChatTestSupport.Fill(fill, 32);
        }

        private Task<ChatTestClient> ConnectAsync(string user, string device)
        {
            return ChatTestClient.ConnectAsync(_server.LocalPort, Token(user, device), Pin, Timeout);
        }

        private static async Task<IReadOnlyList<ChatDeviceBundle>> FetchAsync(ChatTestClient client, string user)
        {
            List<byte> payload = new List<byte>();
            ChatCodec.WriteString(payload, user);
            await client.SendAsync(ChatFrameType.FetchBundle, payload.ToArray(), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.BundleResult, frame.Type);
            (ChatStatus status, IReadOnlyList<ChatDeviceBundle> devices) = ChatTestSupport.ParseBundleResult(frame.Payload);
            Assert.Equal(ChatStatus.Ok, status);
            return devices;
        }

        private static byte[] Id(byte fill)
        {
            return ChatTestSupport.Fill(fill, 16);
        }

        private async Task<ChatStatus> PublishAsync(ChatTestClient client, int prekeys)
        {
            _seed++;
            return await PublishAsync(client, _seed, prekeys);
        }

        private static async Task<ChatStatus> PublishAsync(ChatTestClient client, byte seed, int prekeys)
        {
            await client.SendAsync(ChatFrameType.PublishBundle, ChatTestSupport.BundlePayload(seed, prekeys), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.BundleResult, frame.Type);
            return (ChatStatus)frame.Payload[0];
        }

        private static async Task<ChatQueuedMessage> ReceiveDeliverAsync(ChatTestClient client)
        {
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.Deliver, frame.Type);
            return ChatTestSupport.ParseDeliver(frame.Payload);
        }

        private static async Task<ChatStatus> SendAsync(ChatTestClient client, byte[] messageId, string[] recipients, byte[] envelope)
        {
            await client.SendAsync(ChatFrameType.Send, ChatTestSupport.SendPayload(messageId, Commitment(0x55), recipients, envelope), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.SendResult, frame.Type);
            return (ChatStatus)frame.Payload[16];
        }

        private static async Task<ChatStatus> SendReportAsync(ChatTestClient client, ChatReport report)
        {
            await client.SendAsync(ChatFrameType.Report, ChatTestSupport.ReportPayload(report), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.ReportResult, frame.Type);
            return (ChatStatus)frame.Payload[16];
        }

        private string Token(string user, string device)
        {
            return _issuer.Issue(user, device, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
        }
    }
}
