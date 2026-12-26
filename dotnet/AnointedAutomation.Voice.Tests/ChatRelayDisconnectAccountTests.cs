// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end over loopback TLS: relay tokens from sign-in, device replacement across accounts and account logout.</summary>
    public sealed class ChatRelayDisconnectAccountTests : IAsyncLifetime
    {
        private static readonly X509Certificate2 Certificate = ChatTestSupport.CreateCertificate();
        private static readonly RemoteCertificateValidationCallback Pin = ChatTestSupport.Pin(Certificate);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-signin-token-secret-0123456789");
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly ChatRelayServer _server;

        public ChatRelayDisconnectAccountTests()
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

        /// <summary>Proves that a null account is refused instead of being treated as a match for nothing.</summary>
        [Fact]
        public void DisconnectAccount_NullAccount_ThrowsArgumentNullException()
        {
            // Act and assert
            Assert.Throws<ArgumentNullException>(() => _server.DisconnectAccount(null!));
        }

        /// <summary>Proves that logging one account out closes both of its devices with Invalidated, leaves another account connected, and that a repeat closes nothing.</summary>
        [Fact]
        public async Task DisconnectAccount_TwoDevicesOfOneAccountAndOneOfAnother_ClosesOnlyThatAccount()
        {
            // Arrange
            using ChatTestClient first = await ConnectAsync("account-a", ChatDeviceTokens.NewDeviceId());
            using ChatTestClient second = await ConnectAsync("account-a", ChatDeviceTokens.NewDeviceId());
            using ChatTestClient other = await ConnectAsync("account-b", ChatDeviceTokens.NewDeviceId());

            // Act
            int closed = _server.DisconnectAccount("account-a");
            int repeated = _server.DisconnectAccount("account-a");
            ChatFrame firstFrame = await first.ReceiveAsync(Timeout);
            ChatFrame secondFrame = await second.ReceiveAsync(Timeout);
            await other.SendAsync(ChatFrameType.Ping, Array.Empty<byte>(), Timeout);
            ChatFrame otherFrame = await other.ReceiveAsync(Timeout);

            // Assert
            Assert.Equal(2, closed);
            Assert.Equal(0, repeated);
            Assert.Equal(ChatFrameType.Closing, firstFrame.Type);
            Assert.Equal(VoiceCloseReason.Invalidated, (VoiceCloseReason)firstFrame.Payload[0]);
            Assert.Equal(ChatFrameType.Closing, secondFrame.Type);
            Assert.Equal(VoiceCloseReason.Invalidated, (VoiceCloseReason)secondFrame.Payload[0]);
            Assert.Equal(ChatFrameType.Pong, otherFrame.Type);
        }

        /// <summary>Proves that logging out an account with no open connection closes nothing.</summary>
        [Fact]
        public void DisconnectAccount_UnknownAccount_ReturnsZero()
        {
            // Act
            int closed = _server.DisconnectAccount("account-none");

            // Assert
            Assert.Equal(0, closed);
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>Proves that the same device id signed in under another account replaces the first connection, and that the identity key pin still refuses the second account's key.</summary>
        [Fact]
        public async Task IssueRelayToken_SameDeviceOtherAccount_ReplacesFirstAndKeepsIdentityPin()
        {
            // Arrange
            string deviceId = ChatDeviceTokens.NewDeviceId();
            using ChatTestClient first = await ConnectAsync("account-a", deviceId);
            Assert.Equal(ChatStatus.Ok, await PublishAsync(first, 4));

            // Act
            using ChatTestClient second = await ConnectAsync("account-b", deviceId);
            ChatFrame replaced = await first.ReceiveAsync(Timeout);
            ChatStatus status = await PublishAsync(second, 9);

            // Assert
            Assert.Equal(ChatFrameType.Closing, replaced.Type);
            Assert.Equal(VoiceCloseReason.Replaced, (VoiceCloseReason)replaced.Payload[0]);
            Assert.Equal(ChatStatus.IdentityMismatch, status);
        }

        private Task<ChatTestClient> ConnectAsync(string accountSubject, string deviceId)
        {
            string token = ChatDeviceTokens.IssueRelayToken(_issuer, accountSubject, deviceId, DateTimeOffset.UtcNow);
            return ChatTestClient.ConnectAsync(_server.LocalPort, token, Pin, Timeout);
        }

        private static async Task<ChatStatus> PublishAsync(ChatTestClient client, byte seed)
        {
            await client.SendAsync(ChatFrameType.PublishBundle, ChatTestSupport.BundlePayload(seed, 0), Timeout);
            ChatFrame frame = await client.ReceiveAsync(Timeout);
            Assert.Equal(ChatFrameType.BundleResult, frame.Type);
            return (ChatStatus)frame.Payload[0];
        }
    }
}
