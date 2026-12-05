// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end over loopback TLS: authority, invalidate, limits and control auth.</summary>
    public sealed class VoiceServerIntegrationTests : IAsyncLifetime
    {
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("test-token-secret-0123456789abcdef");
        private static readonly byte[] ControlSecret = Encoding.UTF8.GetBytes("test-control-secret-0123456789abcd");
        // One certificate for the whole class: every server instance serves the same certificate, and the test client also
        // disables TLS session resumption, so Windows Schannel can never hand back a session (and certificate) cached from
        // another instance. The pin below stays a strict SHA-256 match.
        private static readonly X509Certificate2 SharedCertificate = CreateCertificate();
        private static readonly string Thumbprint = SharedCertificate.GetCertHashString(HashAlgorithmName.SHA256);
        private readonly VoiceServer _server;
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly RemoteCertificateValidationCallback _pin = (sender, certificate, chain, errors) => certificate != null
            && string.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256), Thumbprint, StringComparison.OrdinalIgnoreCase);

        public VoiceServerIntegrationTests()
        {
            VoiceServerOptions options = new VoiceServerOptions();
            options.Port = 0;
            options.PreAuthTimeout = TimeSpan.FromSeconds(2);
            _server = new VoiceServer(options, SharedCertificate, new VoiceTokenValidator(TokenSecret), ControlSecret);
            _server.Start();
        }

        private static X509Certificate2 CreateCertificate()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                SubjectAlternativeNameBuilder san = new SubjectAlternativeNameBuilder();
                san.AddDnsName("localhost");
                request.CertificateExtensions.Add(san.Build());
                using (X509Certificate2 created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)))
                {
                    return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
                }
            }
        }

        private SslClientAuthenticationOptions Tls()
        {
            SslClientAuthenticationOptions tls = VoiceClient.DefaultTlsOptions("localhost", _pin);
            tls.AllowTlsResume = false;
            return tls;
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        private Task<VoiceClient> Join(string user, string room)
        {
            string token = _issuer.Issue(user, room, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
            return VoiceClient.ConnectAsync("localhost", _server.LocalPort, token, Tls(), Timeout());
        }

        private Task<VoiceControlClient> Control()
        {
            return VoiceControlClient.ConnectAsync("localhost", _server.LocalPort, ControlSecret, Tls(), Timeout());
        }

        private static CancellationToken Timeout()
        {
            return new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
        }

        private static async Task<VoiceReceivedFrame> NextAudio(VoiceClient client, byte[] buffer, TimeSpan within)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(within))
            {
                while (true)
                {
                    VoiceReceivedFrame frame = await client.ReceiveAsync(buffer, cts.Token);
                    if (!frame.Ok || frame.Type == VoiceFrameType.AudioOut || frame.Type == VoiceFrameType.Closing)
                    {
                        return frame;
                    }
                }
            }
        }

        [Fact]
        public async Task OnlyAllowedListener_ReceivesAudio_StampedWithTokenUser()
        {
            using (VoiceControlClient control = await Control())
            using (VoiceClient speaker = await Join("speaker", "party:1"))
            using (VoiceClient allowed = await Join("allowed", "party:1"))
            using (VoiceClient outside = await Join("outside", "party:1"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("party:1", "allowed", new[] { "speaker" }), Timeout()));
                await speaker.SendAudioAsync(7, new byte[] { 1, 2, 3 }, Timeout());
                byte[] buffer = new byte[VoiceProtocol.MaxAudioOutPayload];
                VoiceReceivedFrame frame = await NextAudio(allowed, buffer, TimeSpan.FromSeconds(5));
                Assert.True(frame.Ok);
                Assert.Equal("speaker", frame.SenderId);
                Assert.Equal(7u, frame.Sequence);
                Assert.Equal(3, frame.OpusLength);
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NextAudio(outside, buffer, TimeSpan.FromMilliseconds(500)));
            }
        }

        [Fact]
        public async Task Invalidate_DropsLiveConnection_WithinSeconds()
        {
            using (VoiceControlClient control = await Control())
            using (VoiceClient victim = await Join("victim", "guild:g:1"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.Invalidate("victim"), Timeout()));
                VoiceReceivedFrame frame = await NextAudio(victim, new byte[VoiceProtocol.MaxAudioOutPayload], TimeSpan.FromSeconds(3));
                Assert.Equal(VoiceFrameType.Closing, frame.Type);
                Assert.Equal(VoiceCloseReason.Invalidated, frame.CloseReason);
            }
        }

        [Fact]
        public async Task ExpiredToken_IsRefused()
        {
            string token = _issuer.Issue("late", "room", DateTimeOffset.UtcNow.AddMinutes(-10), TimeSpan.FromMinutes(5));
            VoiceRejectedException ex = await Assert.ThrowsAsync<VoiceRejectedException>(() => VoiceClient.ConnectAsync("localhost", _server.LocalPort, token, Tls(), Timeout()));
            Assert.Equal(VoiceCloseReason.AuthFailed, ex.Reason);
        }

        [Fact]
        public async Task WrongControlSecret_IsRefused()
        {
            byte[] wrong = Encoding.UTF8.GetBytes("wrong-control-secret-0123456789abcdef");
            VoiceRejectedException ex = await Assert.ThrowsAsync<VoiceRejectedException>(() => VoiceControlClient.ConnectAsync("localhost", _server.LocalPort, wrong, Tls(), Timeout()));
            Assert.Equal(VoiceCloseReason.AuthFailed, ex.Reason);
        }

        [Fact]
        public async Task OversizeAudioFrame_ClosesWithProtocolViolation()
        {
            using (TcpClient tcp = new TcpClient())
            {
                SslStream ssl = await VoiceClient.OpenTlsAsync(tcp, "localhost", _server.LocalPort, Tls(), Timeout());
                {
                    await ssl.WriteAsync(VoiceProtocol.BuildFrame(VoiceFrameType.Hello, Encoding.ASCII.GetBytes(_issuer.Issue("big2", "room-big", DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1)))), Timeout());
                    byte[] buffer = new byte[16];
                    Assert.True(await VoiceProtocol.ReadExactAsync(ssl, buffer, 0, VoiceProtocol.HeaderSize, Timeout()));
                    Assert.Equal((byte)VoiceFrameType.HelloOk, buffer[0]);
                    byte[] oversize = new byte[VoiceProtocol.MaxAudioPayload + 1];
                    await ssl.WriteAsync(VoiceProtocol.BuildFrame(VoiceFrameType.Audio, oversize), Timeout());
                    Assert.True(await VoiceProtocol.ReadExactAsync(ssl, buffer, 0, VoiceProtocol.HeaderSize + 1, Timeout()));
                    Assert.Equal((byte)VoiceFrameType.Closing, buffer[0]);
                    Assert.Equal((byte)VoiceCloseReason.ProtocolViolation, buffer[VoiceProtocol.HeaderSize]);
                }
                ssl.Dispose();
            }
        }

        [Fact]
        public async Task Mute_FromControl_StopsForwarding()
        {
            using (VoiceControlClient control = await Control())
            using (VoiceClient speaker = await Join("loud", "room-mute"))
            using (VoiceClient listener = await Join("ear", "room-mute"))
            {
                await control.SendAsync(VoiceControlCommand.SetAllowed("room-mute", "ear", new[] { "loud" }), Timeout());
                await control.SendAsync(VoiceControlCommand.Mute("room-mute", "loud"), Timeout());
                await speaker.SendAudioAsync(1, new byte[] { 9 }, Timeout());
                byte[] buffer = new byte[VoiceProtocol.MaxAudioOutPayload];
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NextAudio(listener, buffer, TimeSpan.FromMilliseconds(500)));
            }
        }

        [Fact]
        public async Task RejectedCertificate_FailsAndDisposesWithoutJoining()
        {
            SslClientAuthenticationOptions tls = VoiceClient.DefaultTlsOptions("localhost", (sender, certificate, chain, errors) => false);
            tls.AllowTlsResume = false;
            string token = _issuer.Issue("nobody", "room-reject", DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
            await Assert.ThrowsAnyAsync<AuthenticationException>(() => VoiceClient.ConnectAsync("localhost", _server.LocalPort, token, tls, Timeout()));
            Assert.Null(_server.Registry.FindRoom("room-reject"));
        }

        [Fact]
        public async Task LeavingLastMember_EvictsRoomOnServer()
        {
            using (VoiceClient client = await Join("leaver", "room-leave"))
            {
                Assert.NotNull(_server.Registry.FindRoom("room-leave"));
            }
            for (int i = 0; i < 50 && _server.Registry.FindRoom("room-leave") != null; i++)
            {
                await Task.Delay(100);
            }
            Assert.Null(_server.Registry.FindRoom("room-leave"));
        }

        [Fact]
        public async Task Metrics_ExposeBytesOutAndGauges()
        {
            using (VoiceClient first = await Join("metric-a", "room-metrics"))
            using (VoiceClient second = await Join("metric-b", "room-metrics"))
            {
                Assert.True(_server.Metrics.BytesOut >= VoiceProtocol.HeaderSize * 2, "each join writes a HelloOk frame");
                Assert.Equal(1, _server.Metrics.RoomsActive);
                Assert.Equal(2, _server.Metrics.PlayersActive);
            }
        }

        [Fact]
        public async Task Ping_IsAnsweredWithPong()
        {
            using (VoiceClient client = await Join("pinger", "room-ping"))
            {
                await client.SendPingAsync(new byte[] { 4, 2 }, Timeout());
                byte[] buffer = new byte[VoiceProtocol.MaxAudioOutPayload];
                VoiceReceivedFrame frame = await client.ReceiveAsync(buffer, Timeout());
                Assert.Equal(VoiceFrameType.Pong, frame.Type);
                Assert.Equal(2, frame.OpusLength);
            }
        }
    }
}
