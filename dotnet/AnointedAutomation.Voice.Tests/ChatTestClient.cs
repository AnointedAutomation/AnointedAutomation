// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice.Chat;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>One TLS chat connection used by the relay tests: frame send, frame receive and clean disposal.</summary>
    internal sealed class ChatTestClient : IAsyncDisposable, IDisposable
    {
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        private readonly SslStream _ssl;
        private readonly TcpClient _tcp;

        private ChatTestClient(TcpClient tcp, SslStream ssl)
        {
            _tcp = tcp;
            _ssl = ssl;
        }

        public void Dispose()
        {
            _ssl.Dispose();
            _tcp.Dispose();
            _sendGate.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        internal static async Task<ChatTestClient> ConnectAsync(int port, string token, RemoteCertificateValidationCallback pin, TimeSpan timeout)
        {
            ChatTestClient client = await OpenAsync(port, pin, timeout).ConfigureAwait(false);
            await client.SendAsync(ChatFrameType.Hello, Encoding.ASCII.GetBytes(token), timeout).ConfigureAwait(false);
            ChatFrame frame = await client.ReceiveAsync(timeout).ConfigureAwait(false);
            if (frame.Type == ChatFrameType.Closing)
            {
                VoiceCloseReason reason = (VoiceCloseReason)frame.Payload[0];
                await client.DisposeAsync().ConfigureAwait(false);
                throw new ChatRejectedException(reason);
            }

            if (frame.Type != ChatFrameType.HelloOk || frame.Payload.Length != 1 || frame.Payload[0] != (byte)ChatStatus.Ok)
            {
                await client.DisposeAsync().ConfigureAwait(false);
                throw new InvalidOperationException("The chat relay did not answer Hello with HelloOk.");
            }

            return client;
        }

        internal static async Task<ChatTestClient> OpenAsync(int port, RemoteCertificateValidationCallback pin, TimeSpan timeout)
        {
            TcpClient tcp = new TcpClient();
            SslStream? ssl = null;
            try
            {
                using (CancellationTokenSource cts = new CancellationTokenSource(timeout))
                {
                    await tcp.ConnectAsync("localhost", port, cts.Token).ConfigureAwait(false);
                    ssl = new SslStream(tcp.GetStream(), false);
                    SslClientAuthenticationOptions options = new SslClientAuthenticationOptions();
                    options.TargetHost = "localhost";
                    options.RemoteCertificateValidationCallback = pin;
                    options.EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
                    options.AllowTlsResume = false;
                    await ssl.AuthenticateAsClientAsync(options, cts.Token).ConfigureAwait(false);
                }

                return new ChatTestClient(tcp, ssl);
            }
            catch
            {
                if (ssl != null)
                {
                    await ssl.DisposeAsync().ConfigureAwait(false);
                }

                tcp.Dispose();
                throw;
            }
        }

        internal async Task<ChatFrame> ReceiveAsync(TimeSpan timeout)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(timeout))
            {
                byte[] header = new byte[VoiceProtocol.HeaderSize];
                if (!await VoiceProtocol.ReadExactAsync(_ssl, header, 0, VoiceProtocol.HeaderSize, cts.Token).ConfigureAwait(false))
                {
                    throw new IOException("The chat relay closed the connection.");
                }

                int length = (header[1] << 8) | header[2];
                byte[] payload = new byte[length];
                if (length > 0 && !await VoiceProtocol.ReadExactAsync(_ssl, payload, 0, length, cts.Token).ConfigureAwait(false))
                {
                    throw new IOException("The chat relay closed the connection mid-frame.");
                }

                return new ChatFrame((ChatFrameType)header[0], payload);
            }
        }

        internal async Task SendAsync(ChatFrameType type, byte[] payload, TimeSpan timeout)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + payload.Length];
            VoiceProtocol.WriteHeader(frame, (VoiceFrameType)(byte)type, payload.Length);
            payload.CopyTo(frame, VoiceProtocol.HeaderSize);
            await _sendGate.WaitAsync(timeout).ConfigureAwait(false);
            try
            {
                using (CancellationTokenSource cts = new CancellationTokenSource(timeout))
                {
                    await _ssl.WriteAsync(frame, cts.Token).ConfigureAwait(false);
                }
            }
            finally
            {
                _sendGate.Release();
            }
        }
    }

    /// <summary>One received chat frame.</summary>
    internal sealed class ChatFrame
    {
        internal ChatFrame(ChatFrameType type, byte[] payload)
        {
            Type = type;
            Payload = payload;
        }

        internal byte[] Payload { get; }

        internal ChatFrameType Type { get; }
    }

    /// <summary>The relay closed the connection with a reason during the handshake.</summary>
    public sealed class ChatRejectedException : Exception
    {
        /// <summary>Creates the exception with the close reason.</summary>
        /// <param name="reason">The close reason the relay sent.</param>
        public ChatRejectedException(VoiceCloseReason reason)
            : base("The chat relay rejected the connection: " + reason.ToString() + ".")
        {
            Reason = reason;
        }

        /// <summary>The close reason the relay sent.</summary>
        public VoiceCloseReason Reason { get; }
    }
}
