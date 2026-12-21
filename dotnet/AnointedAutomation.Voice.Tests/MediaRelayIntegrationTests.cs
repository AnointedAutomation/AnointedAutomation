// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Media;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end media over loopback TLS: authority, mute, the media rate limit and the separate media queue.</summary>
    public sealed class MediaRelayIntegrationTests : IAsyncLifetime
    {
        private static readonly byte[] ChannelKey = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        private static readonly byte[] ControlSecret = Encoding.UTF8.GetBytes("media-control-secret-0123456789abcd");
        private static readonly X509Certificate2 SharedCertificate = CreateCertificate();
        private static readonly string Thumbprint = SharedCertificate.GetCertHashString(HashAlgorithmName.SHA256);
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("media-token-secret-0123456789abcdef");
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly RemoteCertificateValidationCallback _pin = (sender, certificate, chain, errors) => certificate != null
            && string.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256), Thumbprint, StringComparison.OrdinalIgnoreCase);

        private readonly List<VoiceServer> _servers = new List<VoiceServer>();

        public async Task DisposeAsync()
        {
            foreach (VoiceServer server in _servers)
            {
                await server.StopAsync();
                server.Dispose();
            }
        }

        /// <summary>
        /// Proves a 150,000 byte frame sealed in three fragments survives the relay and reassembles identically with the
        /// same voice channel key, even when the fragments arrive out of order.
        /// </summary>
        [Fact]
        public async Task EncryptedMedia_RoundTripsThroughTheRelay_WithTheEpochKey()
        {
            // Arrange
            VoiceServer server = Start();
            byte[] epochKey = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel-media", 1, epochKey);
            using (MediaCipher cipher = new MediaCipher(epochKey, "speaker", MediaCipher.NewStreamId()))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(epochKey))
            using (VoiceControlClient control = await Control(server))
            using (VoiceClient speaker = await Join(server, "speaker", "media-e2e"))
            using (VoiceClient listener = await Join(server, "listener", "media-e2e"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("media-e2e", "listener", new[] { "speaker" }), Timeout(10)));
                byte[] plain = new byte[150000];
                for (int i = 0; i < plain.Length; i++)
                {
                    plain[i] = (byte)(i * 7);
                }

                byte[][] payloads = new byte[3][];
                for (ushort i = 0; i < 3; i++)
                {
                    byte[] sealedFragment = new byte[MediaCipher.StreamIdSize + 50000 + MediaCipher.TagSize];
                    cipher.SealMediaFragment(VoiceProtocol.MediaTrackCamera, VoiceProtocol.MediaFlagKeyFrame, 0, i, 3, plain.AsSpan(i * 50000, 50000), sealedFragment);
                    payloads[i] = Payload(VoiceProtocol.MediaTrackCamera, VoiceProtocol.MediaFlagKeyFrame, 0, i, 3, sealedFragment);
                }

                // Act: deliver 2, 0, 1 through the relay.
                await speaker.SendMediaAsync(payloads[2], Timeout(20));
                await speaker.SendMediaAsync(payloads[0], Timeout(20));
                await speaker.SendMediaAsync(payloads[1], Timeout(20));

                byte[] buffer = new byte[VoiceProtocol.MaxMediaOutPayload];
                byte[]? assembled = null;
                while (assembled == null)
                {
                    VoiceReceivedFrame frame = await NextMedia(listener, buffer, TimeSpan.FromSeconds(10));
                    Assert.True(frame.Ok);
                    Assert.Equal(VoiceFrameType.MediaOut, frame.Type);
                    if (assembler.Add(buffer.AsSpan(0, frame.MediaOffset + frame.MediaLength), out byte[]? completed, out string? _, out _, out _))
                    {
                        assembled = completed;
                    }
                }

                // Assert
                Assert.Equal(plain, assembled);
                Assert.True(assembler.KeyFrame);
            }
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Proves a listener that does not read loses media (drop oldest in the media queue) while its audio queue still
        /// holds and delivers audio frames from the same sender.
        /// </summary>
        [Fact]
        public async Task MediaQueue_IsSeparateFromAudio_AndDropsOldest()
        {
            // Arrange
            VoiceServerOptions options = new VoiceServerOptions();
            options.MediaBytesPerSecond = 50000000;
            options.MediaBurstBytes = 50000000;
            options.MaxQueuedMediaFrames = 4;
            options.WriteTimeout = TimeSpan.FromSeconds(60);
            VoiceServer server = Start(options);
            using (VoiceControlClient control = await Control(server))
            using (VoiceClient speaker = await Join(server, "sender", "media-queue"))
            using (VoiceClient listener = await Join(server, "listener", "media-queue"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("media-queue", "listener", new[] { "sender" }), Timeout(10)));
                byte[] fragment = new byte[500];
                byte[] buffer = new byte[VoiceProtocol.MaxMediaOutPayload];

                // Act: the listener reads nothing while about 10 MB of media arrives, far beyond socket buffers.
                for (uint frameId = 0; frameId < 20000; frameId++)
                {
                    await speaker.SendMediaAsync(Payload(VoiceProtocol.MediaTrackCamera, 0, frameId, 0, 1, fragment), Timeout(30));
                }

                await speaker.SendAudioAsync(23, new byte[] { 4, 5 }, Timeout(10));
                int mediaReceived = 0;
                VoiceReceivedFrame audio;
                using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                {
                    while (true)
                    {
                        VoiceReceivedFrame frame = await listener.ReceiveAsync(buffer, cts.Token);
                        if (!frame.Ok || frame.Type == VoiceFrameType.AudioOut)
                        {
                            audio = frame;
                            break;
                        }

                        if (frame.Type == VoiceFrameType.MediaOut)
                        {
                            mediaReceived++;
                        }
                    }
                }

                // The writer drains audio first, so audio can arrive before the queued media is written. Drain the
                // remaining media with a short timeout so the count does not depend on which queue the writer served first.
                mediaReceived += await DrainMediaAsync(listener, buffer);

                // Assert: every media frame was either queued for the listener or dropped from its full media queue,
                // so the drop counter proves the queue stayed bounded and the audio queue was untouched.
                Assert.Equal(20000L, server.Metrics.MediaFramesOut);
                Assert.True(server.Metrics.MediaFramesDropped > 0);
                Assert.True(audio.Ok);
                Assert.Equal(VoiceFrameType.AudioOut, audio.Type);
                Assert.Equal(23u, audio.Sequence);
                Assert.True(mediaReceived > 0);
            }
        }

        /// <summary>
        /// Proves the media rate limit only drops media: the connection stays open, the counter rises and audio from the
        /// same sender is still delivered.
        /// </summary>
        [Fact]
        public async Task MediaRateLimit_DropsMedia_ButKeepsTheConnectionAndAudio()
        {
            // Arrange
            VoiceServer server = Start();
            using (VoiceControlClient control = await Control(server))
            using (VoiceClient speaker = await Join(server, "sender", "media-rate"))
            using (VoiceClient listener = await Join(server, "listener", "media-rate"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("media-rate", "listener", new[] { "sender" }), Timeout(10)));
                byte[] fragment = new byte[1000];
                byte[] buffer = new byte[VoiceProtocol.MaxMediaOutPayload];

                // Act: 606,000 payload bytes in one second is above the 524,288 byte media burst.
                for (uint frameId = 0; frameId < 600; frameId++)
                {
                    await speaker.SendMediaAsync(Payload(VoiceProtocol.MediaTrackCamera, 1, frameId, 0, 1, fragment), Timeout(20));
                }

                await speaker.SendAudioAsync(17, new byte[] { 1, 2, 3 }, Timeout(10));
                VoiceReceivedFrame audio = await NextAudio(listener, buffer, TimeSpan.FromSeconds(10));

                // Assert
                Assert.True(server.Metrics.MediaFramesRateLimited > 0);
                Assert.True(audio.Ok);
                Assert.Equal(VoiceFrameType.AudioOut, audio.Type);
                Assert.Equal(17u, audio.Sequence);
            }
        }

        /// <summary>Proves a muted sender's media reaches nobody, exactly like audio.</summary>
        [Fact]
        public async Task Media_FromMutedSpeaker_ReachesNobody()
        {
            // Arrange
            VoiceServer server = Start();
            using (VoiceControlClient control = await Control(server))
            using (VoiceClient speaker = await Join(server, "loud", "media-mute"))
            using (VoiceClient listener = await Join(server, "ear", "media-mute"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("media-mute", "ear", new[] { "loud" }), Timeout(10)));
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.Mute("media-mute", "loud"), Timeout(10)));
                byte[] payload = Payload(VoiceProtocol.MediaTrackScreen, 1, 0, 0, 1, new byte[] { 9, 9 });

                // Act
                await speaker.SendMediaAsync(payload, Timeout(10));

                // Assert
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NextMedia(listener, new byte[VoiceProtocol.MaxMediaOutPayload], TimeSpan.FromMilliseconds(500)));
            }
        }

        /// <summary>
        /// Proves a Media frame reaches only the listener whose allowed set holds the sender, stamped with the token
        /// sender id and byte for byte unchanged.
        /// </summary>
        [Fact]
        public async Task Media_ReachesOnlyTheAllowedListener_StampedByTheServer()
        {
            // Arrange
            VoiceServer server = Start();
            using (VoiceControlClient control = await Control(server))
            using (VoiceClient speaker = await Join(server, "speaker", "media-room"))
            using (VoiceClient allowed = await Join(server, "allowed", "media-room"))
            using (VoiceClient outside = await Join(server, "outside", "media-room"))
            {
                Assert.Equal(VoiceControlStatus.Ok, await control.SendAsync(VoiceControlCommand.SetAllowed("media-room", "allowed", new[] { "speaker" }), Timeout(10)));
                byte[] payload = Payload(VoiceProtocol.MediaTrackCamera, 0, 0, 0, 1, new byte[] { 1, 2, 3, 4 });
                byte[] buffer = new byte[VoiceProtocol.MaxMediaOutPayload];

                // Act
                await speaker.SendMediaAsync(payload, Timeout(10));
                VoiceReceivedFrame frame = await NextMedia(allowed, buffer, TimeSpan.FromSeconds(5));

                // Assert
                Assert.True(frame.Ok);
                Assert.Equal(VoiceFrameType.MediaOut, frame.Type);
                Assert.Equal("speaker", frame.SenderId);
                Assert.Equal(payload.Length, frame.MediaLength);
                Assert.Equal(payload, buffer.AsSpan(frame.MediaOffset, frame.MediaLength).ToArray());
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NextMedia(outside, buffer, TimeSpan.FromMilliseconds(500)));
            }
        }

        private Task<VoiceControlClient> Control(VoiceServer server)
        {
            return VoiceControlClient.ConnectAsync("localhost", server.LocalPort, ControlSecret, Tls(), Timeout(10));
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

        private static async Task<int> DrainMediaAsync(VoiceClient listener, byte[] buffer)
        {
            int mediaReceived = 0;
            using (CancellationTokenSource drain = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
            {
                while (true)
                {
                    VoiceReceivedFrame frame = default(VoiceReceivedFrame);
                    Exception? timeout = await Record.ExceptionAsync(async () =>
                    {
                        frame = await listener.ReceiveAsync(buffer, drain.Token);
                    });
                    if (timeout != null)
                    {
                        Assert.IsType<OperationCanceledException>(timeout);
                        break;
                    }

                    if (!frame.Ok || frame.Type == VoiceFrameType.Closing)
                    {
                        break;
                    }

                    if (frame.Type == VoiceFrameType.MediaOut)
                    {
                        mediaReceived++;
                    }
                }
            }
            return mediaReceived;
        }

        private Task<VoiceClient> Join(VoiceServer server, string user, string room)
        {
            string token = _issuer.Issue(user, room, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
            return VoiceClient.ConnectAsync("localhost", server.LocalPort, token, Tls(), Timeout(10));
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

        private static async Task<VoiceReceivedFrame> NextMedia(VoiceClient client, byte[] buffer, TimeSpan within)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(within))
            {
                while (true)
                {
                    VoiceReceivedFrame frame = await client.ReceiveAsync(buffer, cts.Token);
                    if (!frame.Ok || frame.Type == VoiceFrameType.MediaOut || frame.Type == VoiceFrameType.Closing)
                    {
                        return frame;
                    }
                }
            }
        }

        private static byte[] Payload(byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, ReadOnlySpan<byte> fragment)
        {
            byte[] payload = new byte[VoiceProtocol.MediaHeaderSize + fragment.Length];
            payload[0] = track;
            payload[1] = flags;
            BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(2, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(6, 2), fragmentIndex);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(8, 2), fragmentCount);
            fragment.CopyTo(payload.AsSpan(VoiceProtocol.MediaHeaderSize));
            return payload;
        }

        private VoiceServer Start(VoiceServerOptions? options = null)
        {
            VoiceServerOptions actual = new VoiceServerOptions();
            if (options != null)
            {
                actual = options;
            }
            actual.Port = 0;
            actual.PreAuthTimeout = TimeSpan.FromSeconds(2);
            VoiceServer server = new VoiceServer(actual, SharedCertificate, new VoiceTokenValidator(TokenSecret), ControlSecret);
            server.Start();
            _servers.Add(server);
            return server;
        }

        private static CancellationToken Timeout(int seconds)
        {
            return new CancellationTokenSource(TimeSpan.FromSeconds(seconds)).Token;
        }

        private SslClientAuthenticationOptions Tls()
        {
            SslClientAuthenticationOptions tls = VoiceClient.DefaultTlsOptions("localhost", _pin);
            tls.AllowTlsResume = false;
            return tls;
        }
    }
}
