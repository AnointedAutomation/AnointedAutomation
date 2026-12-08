// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>End-to-end over loopback TLS: relay token auth, identity key pin, device replacement and account logout.</summary>
    public sealed class ChatRelayDisconnectAccountTests : IAsyncLifetime
    {
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-test-token-secret-0123456789abc");
        private static readonly X509Certificate2 SharedCertificate = CreateCertificate();
        private static readonly string Thumbprint = SharedCertificate.GetCertHashString(HashAlgorithmName.SHA256);
        private readonly ChatRelayServer _server;
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly RemoteCertificateValidationCallback _pin = (sender, certificate, chain, errors) => certificate != null
            && string.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256), Thumbprint, StringComparison.OrdinalIgnoreCase);

        public ChatRelayDisconnectAccountTests()
        {
            ChatRelayOptions options = new ChatRelayOptions();
            options.Port = 0;
            options.PreAuthTimeout = TimeSpan.FromSeconds(2);
            _server = new ChatRelayServer(options, SharedCertificate, new VoiceTokenValidator(TokenSecret));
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

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        private SslClientAuthenticationOptions Tls()
        {
            SslClientAuthenticationOptions tls = VoiceClient.DefaultTlsOptions("localhost", _pin);
            tls.AllowTlsResume = false;
            return tls;
        }

        private static CancellationToken Timeout()
        {
            return new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
        }

        private Task<TestClient> Connect(string accountSubject, string deviceName)
        {
            string token = _issuer.Issue(accountSubject, DeviceId(deviceName), DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
            return TestClient.ConnectAsync("localhost", _server.LocalPort, token, Tls(), Timeout());
        }

        /// <summary>Turns a readable device name into the 22 character base64url shape the relay requires as a device id.</summary>
        private static string DeviceId(string deviceName)
        {
            return deviceName + new string('0', ChatDeviceTokens.DeviceIdLength - deviceName.Length);
        }

        private static async Task<ChatStatus> PublishAsync(TestClient client, byte[] identityKey)
        {
            CancellationToken cancellationToken = Timeout();
            await client.SendAsync(ChatFrameType.PublishBundle, identityKey, cancellationToken);
            (ChatFrameType type, byte[] payload) = await client.ReadAsync(cancellationToken);
            if (type != ChatFrameType.BundleResult || payload.Length < 1)
            {
                throw new InvalidOperationException("The chat relay did not answer the identity bundle.");
            }
            return (ChatStatus)payload[0];
        }

        /// <summary>Proves that logging one account out closes both of its devices with Invalidated and leaves another account connected.</summary>
        [Fact]
        public async Task DisconnectAccount_TwoDevicesOfOneAccount_ClosesBothWithInvalidatedAndKeepsAnotherAccount()
        {
            using (TestClient first = await Connect("account-a", "device-a1"))
            using (TestClient second = await Connect("account-a", "device-a2"))
            using (TestClient other = await Connect("account-b", "device-b1"))
            {
                // Act
                int closed = _server.DisconnectAccount("account-a");

                // Assert
                Assert.Equal(2, closed);
                (ChatFrameType firstType, byte[] firstPayload) = await first.ReadAsync(Timeout());
                Assert.Equal(ChatFrameType.Closing, firstType);
                Assert.Equal((byte)VoiceCloseReason.Invalidated, firstPayload[0]);
                (ChatFrameType secondType, byte[] secondPayload) = await second.ReadAsync(Timeout());
                Assert.Equal(ChatFrameType.Closing, secondType);
                Assert.Equal((byte)VoiceCloseReason.Invalidated, secondPayload[0]);
                await other.SendAsync(ChatFrameType.Ping, Array.Empty<byte>(), Timeout());
                (ChatFrameType otherType, byte[] otherPayload) = await other.ReadAsync(Timeout());
                Assert.Equal(ChatFrameType.Pong, otherType);
                Assert.Empty(otherPayload);
            }
        }

        /// <summary>Proves that logging the same account out twice closes nothing the second time, so a host retry is harmless.</summary>
        [Fact]
        public async Task DisconnectAccount_RepeatedForTheSameAccount_ReturnsZeroTheSecondTime()
        {
            using (TestClient device = await Connect("account-c", "device-c1"))
            {
                // Act
                int first = _server.DisconnectAccount("account-c");
                int second = _server.DisconnectAccount("account-c");

                // Assert
                Assert.Equal(1, first);
                Assert.Equal(0, second);
            }
        }

        /// <summary>Proves that a voice room token signed with the relay secret is refused with AuthFailed, so a voice room id can never authenticate as a chat device.</summary>
        [Fact]
        public async Task Hello_WithAVoiceRoomIdAsTheTokenRoomId_ClosesWithAuthFailed()
        {
            // Arrange
            string token = _issuer.Issue("account-h", "party:abc", DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
            using (TestClient client = await TestClient.OpenAsync("localhost", _server.LocalPort, Tls(), Timeout()))
            {
                // Act
                await client.SendAsync(ChatFrameType.Hello, Encoding.ASCII.GetBytes(token), Timeout());
                (ChatFrameType type, byte[] payload) = await client.ReadAsync(Timeout());

                // Assert
                Assert.Equal(ChatFrameType.Closing, type);
                Assert.Equal((byte)VoiceCloseReason.AuthFailed, payload[0]);
            }
            Assert.Equal(0L, _server.Metrics.ConnectionsAccepted);
        }

        /// <summary>Proves that an account that never connected is not an error: nothing is closed and zero is returned.</summary>
        [Fact]
        public void DisconnectAccount_UnknownAccount_ReturnsZero()
        {
            // Act
            int closed = _server.DisconnectAccount("account-never-connected");

            // Assert
            Assert.Equal(0, closed);
        }

        /// <summary>Proves that a second socket for the same device id under another account replaces the first with Replaced.</summary>
        [Fact]
        public async Task ConnectSameDeviceWithAnotherAccount_ClosesTheFirstConnectionWithReplaced()
        {
            using (TestClient first = await Connect("account-d", "device-d1"))
            using (TestClient second = await Connect("account-e", "device-d1"))
            {
                // Act
                (ChatFrameType replacedType, byte[] replacedPayload) = await first.ReadAsync(Timeout());

                // Assert
                Assert.Equal(ChatFrameType.Closing, replacedType);
                Assert.Equal((byte)VoiceCloseReason.Replaced, replacedPayload[0]);
                await second.SendAsync(ChatFrameType.Ping, Array.Empty<byte>(), Timeout());
                (ChatFrameType aliveType, byte[] alivePayload) = await second.ReadAsync(Timeout());
                Assert.Equal(ChatFrameType.Pong, aliveType);
                Assert.Empty(alivePayload);
            }
        }

        /// <summary>Proves that the identity key pinned by the first publish survives an account switch on the same device id: another key returns IdentityMismatch and the pinned key still returns Ok.</summary>
        [Fact]
        public async Task PublishBundle_AnotherIdentityKeyOnTheSameDevice_ReturnsIdentityMismatch()
        {
            byte[] pinnedKey = new byte[32];
            pinnedKey[0] = 1;
            byte[] otherKey = new byte[32];
            otherKey[0] = 2;
            using (TestClient first = await Connect("account-f", "device-f1"))
            {
                ChatStatus published = await PublishAsync(first, pinnedKey);

                // Act
                using (TestClient second = await Connect("account-g", "device-f1"))
                {
                    ChatStatus mismatch = await PublishAsync(second, otherKey);
                    ChatStatus again = await PublishAsync(second, pinnedKey);

                    // Assert
                    Assert.Equal(ChatStatus.Ok, published);
                    Assert.Equal(ChatStatus.IdentityMismatch, mismatch);
                    Assert.Equal(ChatStatus.Ok, again);
                }
            }
        }

        private sealed class TestClient : IDisposable
        {
            private readonly TcpClient _tcp;
            private readonly SslStream _ssl;

            private TestClient(TcpClient tcp, SslStream ssl)
            {
                _tcp = tcp;
                _ssl = ssl;
            }

            internal static async Task<TestClient> OpenAsync(string host, int port, SslClientAuthenticationOptions tls, CancellationToken cancellationToken)
            {
                TcpClient tcp = new TcpClient();
                SslStream ssl = await VoiceClient.OpenTlsAsync(tcp, host, port, tls, cancellationToken).ConfigureAwait(false);
                return new TestClient(tcp, ssl);
            }

            internal static async Task<TestClient> ConnectAsync(string host, int port, string token, SslClientAuthenticationOptions tls, CancellationToken cancellationToken)
            {
                TestClient client = await OpenAsync(host, port, tls, cancellationToken).ConfigureAwait(false);
                try
                {
                    await client.SendAsync(ChatFrameType.Hello, Encoding.ASCII.GetBytes(token), cancellationToken).ConfigureAwait(false);
                    (ChatFrameType type, byte[] payload) = await client.ReadAsync(cancellationToken).ConfigureAwait(false);
                    if (type != ChatFrameType.HelloOk || payload.Length != 1 || payload[0] != (byte)ChatStatus.Ok)
                    {
                        throw new InvalidOperationException("The chat relay refused the test connection.");
                    }
                    return client;
                }
                catch (Exception)
                {
                    client.Dispose();
                    throw;
                }
            }

            internal async Task SendAsync(ChatFrameType type, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
            {
                byte[] frame = new byte[VoiceProtocol.HeaderSize + payload.Length];
                frame[0] = (byte)type;
                BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(1, 2), (ushort)payload.Length);
                payload.Span.CopyTo(frame.AsSpan(VoiceProtocol.HeaderSize));
                await _ssl.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            }

            internal async Task<(ChatFrameType Type, byte[] Payload)> ReadAsync(CancellationToken cancellationToken)
            {
                byte[] header = new byte[VoiceProtocol.HeaderSize];
                if (!await VoiceProtocol.ReadExactAsync(_ssl, header, 0, VoiceProtocol.HeaderSize, cancellationToken).ConfigureAwait(false))
                {
                    throw new IOException("The chat relay closed the connection before a frame arrived.");
                }
                int length = (header[1] << 8) | header[2];
                byte[] payload = new byte[length];
                if (length > 0 && !await VoiceProtocol.ReadExactAsync(_ssl, payload, 0, length, cancellationToken).ConfigureAwait(false))
                {
                    throw new IOException("The chat relay closed the connection inside a frame.");
                }
                return ((ChatFrameType)header[0], payload);
            }

            public void Dispose()
            {
                _ssl.Dispose();
                _tcp.Dispose();
            }
        }
    }
}
