// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Lifecycle contract of a <see cref="VoiceServer"/> that is not started, and sockets it cannot serve.</summary>
    public sealed class VoiceServerLifecycleTests
    {
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("test-token-secret-0123456789abcdef");
        private static readonly byte[] ControlSecret = Encoding.UTF8.GetBytes("test-control-secret-0123456789abcd");

        private static VoiceServer NewServer(X509Certificate2 certificate)
        {
            VoiceServerOptions options = new VoiceServerOptions();
            options.Port = 0;
            return new VoiceServer(options, certificate, new VoiceTokenValidator(TokenSecret), ControlSecret);
        }

        private static X509Certificate2 NewCertificate()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using (X509Certificate2 created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)))
                {
                    return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
                }
            }
        }

        [Fact]
        public void LocalPort_BeforeStart_ThrowsInvalidOperation()
        {
            using (X509Certificate2 certificate = NewCertificate())
            using (VoiceServer server = NewServer(certificate))
            {
                Assert.Throws<InvalidOperationException>(() => server.LocalPort);
            }
        }

        [Fact]
        public async Task StopAsync_BeforeStart_ThrowsInvalidOperation()
        {
            using (X509Certificate2 certificate = NewCertificate())
            using (VoiceServer server = NewServer(certificate))
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => server.StopAsync());
            }
        }

        [Fact]
        public async Task HandleSocketAsync_SocketWithoutRemoteEndpoint_IsDisposedAndWarningLogged()
        {
            List<LogMessage> logs = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (logs)
                {
                    logs.Add(e.Log);
                }
            };
            using (X509Certificate2 certificate = NewCertificate())
            using (VoiceServer server = NewServer(certificate))
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                LogMessage.LogAdded += handler;
                try
                {
                    await server.HandleSocketAsync(socket);
                }
                finally
                {
                    LogMessage.LogAdded -= handler;
                }

                Assert.Throws<ObjectDisposedException>(() => socket.Available);
                List<LogMessage> refused;
                lock (logs)
                {
                    refused = logs.FindAll(l => l.Message != null && l.Message.Contains("Voice connection refused: no remote endpoint"));
                }
                Assert.Single(refused);
                Assert.Equal(MessageType.Warning, refused[0].messageType);
            }
        }
    }
}
