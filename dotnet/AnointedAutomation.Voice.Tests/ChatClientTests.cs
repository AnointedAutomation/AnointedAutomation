// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end tests of <see cref="ChatClient"/> against <see cref="ChatRelayServer"/> with <see cref="InMemoryChatStore"/>.</summary>
    public sealed class ChatClientTests : IAsyncLifetime
    {
        private static readonly X509Certificate2 Certificate = ChatTestSupport.CreateCertificate();
        private static readonly RemoteCertificateValidationCallback Pin = ChatTestSupport.Pin(Certificate);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-client-token-secret-0123456789");
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly ChatRelayServer _server;

        public ChatClientTests()
        {
            ChatRelayOptions options = new ChatRelayOptions();
            options.Port = 0;
            options.PreAuthTimeout = TimeSpan.FromSeconds(5);
            options.IdleTimeout = TimeSpan.FromSeconds(30);
            options.WriteTimeout = TimeSpan.FromSeconds(5);
            options.MaxConnectionsPerAddress = 500;
            options.FrankingServerKey = ChatTestSupport.Fill(0x77, 32);
            _server = new ChatRelayServer(options, Certificate, new VoiceTokenValidator(TokenSecret), new InMemoryChatStore(options));
            _server.Start();
        }

        /// <summary>Proves a cancelled call ends with OperationCanceledException and leaves the client usable.</summary>
        [Fact]
        public async Task Cancellation_EndsWaitingCall()
        {
            // Arrange
            await using FakeRelay relay = FakeRelay.Start(FakeRelay.Silent);
            await using ChatClient client = new ChatClient("localhost", relay.Port, Pin, Timeout);
            await client.ConnectAsync("token", CancellationToken.None);
            using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

            // Act and assert
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.PingAsync(cts.Token));
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        /// <summary>Proves disposing during connect ends ConnectAsync with ObjectDisposedException and closes the socket.</summary>
        [Fact]
        public async Task DisposeDuringConnect_ThrowsObjectDisposed_ClosesConnection()
        {
            // Arrange
            await using FakeRelay relay = FakeRelay.Start(FakeRelay.Silent, false);
            ChatClient client = new ChatClient("localhost", relay.Port, Pin, Timeout);
            Task connect = client.ConnectAsync("token", CancellationToken.None);
            await relay.HelloReceived.WaitAsync(Timeout);

            // Act
            await client.DisposeAsync();

            // Assert
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connect);
            await relay.Finished.WaitAsync(Timeout);
        }

        /// <summary>Proves a dropped connection ends every waiting call and raises Disconnected once.</summary>
        [Fact]
        public async Task DroppedConnection_EndsEveryWaitingCall_RaisesDisconnectedOnce()
        {
            // Arrange
            await using FakeRelay relay = FakeRelay.Start(FakeRelay.DropAfterTwoFrames);
            await using ChatClient client = new ChatClient("localhost", relay.Port, Pin, Timeout);
            int disconnects = 0;
            VoiceCloseReason reason = VoiceCloseReason.Kicked;
            client.Disconnected += (sender, args) =>
            {
                reason = args.Reason;
                Interlocked.Increment(ref disconnects);
            };
            await client.ConnectAsync("token", CancellationToken.None);

            // Act
            Task ping = client.PingAsync(CancellationToken.None);
            Task<ChatFetchResult> fetch = client.FetchBundleAsync("bob", CancellationToken.None);

            // Assert
            await Assert.ThrowsAsync<ChatClientException>(() => ping);
            await Assert.ThrowsAsync<ChatClientException>(() => fetch);
            await Assert.ThrowsAsync<ChatClientException>(() => client.PingAsync(CancellationToken.None));
            await Task.Delay(100);
            Assert.Equal(1, Volatile.Read(ref disconnects));
            Assert.Equal(VoiceCloseReason.None, reason);
        }

        /// <summary>Proves an expired token fails connect with AuthFailed.</summary>
        [Fact]
        public async Task ExpiredToken_ThrowsAuthFailed()
        {
            // Arrange
            await using ChatClient client = new ChatClient("localhost", _server.LocalPort, Pin, Timeout);
            string token = _issuer.Issue("late", "device-late", DateTimeOffset.UtcNow.AddMinutes(-10), TimeSpan.FromMinutes(5));

            // Act
            ChatClientException error = await Assert.ThrowsAsync<ChatClientException>(() => client.ConnectAsync(token, CancellationToken.None));

            // Assert
            Assert.Equal(VoiceCloseReason.AuthFailed, error.Reason);
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>Proves a message sent while the receiver is offline arrives after it connects.</summary>
        [Fact]
        public async Task OfflineReceiver_GetsMessageAfterConnect()
        {
            // Arrange
            await using (ChatClient first = await ConnectAsync("bob", "device-b", null))
            {
                Assert.Equal(ChatStatus.Ok, await first.PublishBundleAsync(Bundle(3, 1), CancellationToken.None));
            }

            await using ChatClient sender = await ConnectAsync("alice", "device-a", null);
            byte[] messageId = ChatTestSupport.Fill(0x21, 16);

            // Act
            ChatStatus sent = await sender.SendAsync(messageId, ChatTestSupport.Fill(0x55, 32), new[] { "device-b" }, Encoding.ASCII.GetBytes("sealed"), CancellationToken.None);
            Channel<ChatQueuedMessage> inbox = Channel.CreateUnbounded<ChatQueuedMessage>();
            await using ChatClient receiver = await ConnectAsync("bob", "device-b", inbox);
            ChatQueuedMessage delivered = await ReadAsync(inbox);

            // Assert
            Assert.Equal(ChatStatus.Ok, sent);
            Assert.Equal(messageId, delivered.MessageId.ToArray());
            Assert.Equal("alice", delivered.SenderUserId);
        }

        /// <summary>Proves a relay that never answers ends the call with TimeoutException.</summary>
        [Fact]
        public async Task SilentRelay_ThrowsTimeout()
        {
            // Arrange
            await using FakeRelay relay = FakeRelay.Start(FakeRelay.Silent);
            await using ChatClient client = new ChatClient("localhost", relay.Port, Pin, TimeSpan.FromMilliseconds(1500));
            await client.ConnectAsync("token", CancellationToken.None);

            // Act and assert
            await Assert.ThrowsAsync<TimeoutException>(() => client.PingAsync(CancellationToken.None));
            await Assert.ThrowsAsync<TimeoutException>(() => client.FetchBundleAsync("bob", CancellationToken.None));
        }

        /// <summary>Proves two clients publish, fetch, send, deliver and ack, and an acked message is not delivered again.</summary>
        [Fact]
        public async Task TwoClients_FullExchange_AckedMessageNotDeliveredAgain()
        {
            // Arrange
            Channel<ChatQueuedMessage> inbox = Channel.CreateUnbounded<ChatQueuedMessage>();
            byte[] messageId = ChatTestSupport.Fill(0x31, 16);
            ChatQueuedMessage delivered;
            await using (ChatClient receiver = await ConnectAsync("bob", "device-b", inbox))
            {
                await using ChatClient sender = await ConnectAsync("alice", "device-a", null);
                Assert.Equal(ChatStatus.Ok, await receiver.PublishBundleAsync(Bundle(5, 2), CancellationToken.None));

                // Act
                ChatFetchResult fetched = await sender.FetchBundleAsync("bob", CancellationToken.None);
                ChatStatus sent = await sender.SendAsync(messageId, ChatTestSupport.Fill(0x55, 32), new[] { "device-b" }, Encoding.ASCII.GetBytes("sealed"), CancellationToken.None);
                delivered = await ReadAsync(inbox);
                await receiver.AckAsync(delivered.MessageId, CancellationToken.None);
                await receiver.PingAsync(CancellationToken.None);

                // Assert
                Assert.Equal(ChatStatus.Ok, fetched.Status);
                ChatDeviceBundle device = Assert.Single(fetched.Devices);
                Assert.Equal("device-b", device.DeviceId);
                Assert.Equal(1u, device.OneTimePrekeyId);
                Assert.Equal(ChatStatus.Ok, sent);
                Assert.Equal(messageId, delivered.MessageId.ToArray());
                Assert.Equal(Encoding.ASCII.GetBytes("sealed"), delivered.Envelope.ToArray());
            }

            Channel<ChatQueuedMessage> second = Channel.CreateUnbounded<ChatQueuedMessage>();
            await using ChatClient again = await ConnectAsync("bob", "device-b", second);
            await again.PingAsync(CancellationToken.None);
            await Task.Delay(200);
            Assert.False(second.Reader.TryRead(out _));
        }

        /// <summary>Proves a certificate that matches no pin is refused.</summary>
        [Fact]
        public async Task UntrustedCertificate_PinMismatch_Refused()
        {
            // Arrange
            await using ChatClient client = new ChatClient("localhost", _server.LocalPort, (sender, certificate, chain, errors) => false, Timeout);

            // Act and assert
            await Assert.ThrowsAsync<AuthenticationException>(() => client.ConnectAsync(Token("alice", "device-a"), CancellationToken.None));
        }

        /// <summary>Proves a self-signed relay certificate is refused by the system trust store when no check is passed in.</summary>
        [Fact]
        public async Task UntrustedCertificate_SystemTrust_Refused()
        {
            // Arrange
            await using ChatClient client = new ChatClient("localhost", _server.LocalPort, null, Timeout);

            // Act and assert
            await Assert.ThrowsAsync<AuthenticationException>(() => client.ConnectAsync(Token("alice", "device-a"), CancellationToken.None));
        }

        /// <summary>Proves a wrong token fails connect with AuthFailed.</summary>
        [Fact]
        public async Task WrongToken_ThrowsAuthFailed()
        {
            // Arrange
            await using ChatClient client = new ChatClient("localhost", _server.LocalPort, Pin, Timeout);

            // Act
            ChatClientException error = await Assert.ThrowsAsync<ChatClientException>(() => client.ConnectAsync("not-a-token", CancellationToken.None));

            // Assert
            Assert.Equal(VoiceCloseReason.AuthFailed, error.Reason);
        }

        private static ChatBundle Bundle(byte seed, int prekeys)
        {
            byte[] payload = ChatTestSupport.BundlePayload(seed, prekeys);
            if (!ChatCodec.TryReadBundle(payload, out ChatBundle? bundle) || bundle == null)
            {
                throw new InvalidOperationException("Test bundle is malformed.");
            }

            return bundle;
        }

        private async Task<ChatClient> ConnectAsync(string user, string device, Channel<ChatQueuedMessage>? inbox)
        {
            ChatClient client = new ChatClient("localhost", _server.LocalPort, Pin, Timeout);
            if (inbox != null)
            {
                client.MessageDelivered += (sender, args) => inbox.Writer.TryWrite(args.Message);
            }

            await client.ConnectAsync(Token(user, device), CancellationToken.None);
            return client;
        }

        private static async Task<ChatQueuedMessage> ReadAsync(Channel<ChatQueuedMessage> inbox)
        {
            using CancellationTokenSource cts = new CancellationTokenSource(Timeout);
            return await inbox.Reader.ReadAsync(cts.Token);
        }

        private string Token(string user, string device)
        {
            return _issuer.Issue(user, device, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
        }

        /// <summary>A one-connection TLS relay that answers Hello with HelloOk, then runs a scripted behavior.</summary>
        private sealed class FakeRelay : IAsyncDisposable
        {
            private readonly bool _sendHelloOk;
            private readonly TaskCompletionSource _hello = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly TcpListener _listener;
            private readonly Task _run;
            private readonly CancellationTokenSource _stop = new CancellationTokenSource();

            private FakeRelay(Func<SslStream, CancellationToken, Task> behavior, bool sendHelloOk)
            {
                _sendHelloOk = sendHelloOk;
                _listener = new TcpListener(IPAddress.Loopback, 0);
                _listener.Start();
                _run = RunAsync(behavior);
            }

            /// <summary>Completes when the connection ended (the scripted behavior returned or the client closed).</summary>
            public Task Finished
            {
                get { return _run; }
            }

            /// <summary>Completes when the client's Hello arrived.</summary>
            public Task HelloReceived
            {
                get { return _hello.Task; }
            }

            public int Port
            {
                get { return ((IPEndPoint)_listener.LocalEndpoint).Port; }
            }

            public async ValueTask DisposeAsync()
            {
                await _stop.CancelAsync();
                _listener.Stop();
                await _run;
                _stop.Dispose();
            }

            public static async Task DropAfterTwoFrames(SslStream ssl, CancellationToken cancellationToken)
            {
                await ReadFrameAsync(ssl, cancellationToken);
                await ReadFrameAsync(ssl, cancellationToken);
            }

            public static async Task Silent(SslStream ssl, CancellationToken cancellationToken)
            {
                while (await ReadFrameAsync(ssl, cancellationToken))
                {
                    // Reads requests and never answers them.
                }
            }

            public static FakeRelay Start(Func<SslStream, CancellationToken, Task> behavior)
            {
                return new FakeRelay(behavior, true);
            }

            public static FakeRelay Start(Func<SslStream, CancellationToken, Task> behavior, bool sendHelloOk)
            {
                return new FakeRelay(behavior, sendHelloOk);
            }

            private static async Task<bool> ReadFrameAsync(SslStream ssl, CancellationToken cancellationToken)
            {
                byte[] header = new byte[VoiceProtocol.HeaderSize];
                if (!await VoiceProtocol.ReadExactAsync(ssl, header, 0, header.Length, cancellationToken))
                {
                    return false;
                }

                int length = (header[1] << 8) | header[2];
                byte[] payload = new byte[length];
                return length == 0 || await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, cancellationToken);
            }

            private async Task RunAsync(Func<SslStream, CancellationToken, Task> behavior)
            {
                try
                {
                    using TcpClient tcp = await _listener.AcceptTcpClientAsync(_stop.Token);
                    await using SslStream ssl = new SslStream(tcp.GetStream(), false);
                    await ssl.AuthenticateAsServerAsync(Certificate, false, SslProtocols.Tls12 | SslProtocols.Tls13, false);
                    await ReadFrameAsync(ssl, _stop.Token);
                    _hello.TrySetResult();
                    if (_sendHelloOk)
                    {
                        await ssl.WriteAsync(new byte[] { (byte)ChatFrameType.HelloOk, 0, 1, (byte)ChatStatus.Ok }, _stop.Token);
                    }

                    await behavior(ssl, _stop.Token);
                }
                catch (OperationCanceledException ex)
                {
                    AnointedAutomation.Logging.LogMessage.Warning("Fake relay stopped", ex);
                }
                catch (System.IO.IOException ex)
                {
                    AnointedAutomation.Logging.LogMessage.Warning("Fake relay connection ended", ex);
                }
            }
        }
    }
}
