// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Binary;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Voice
{

    /// <summary>
    /// Control channel client for the host API: authenticates with the shared secret and sends commands, one ack each.
    /// Mute, kick, invalidate and allowed sets take effect on the server before the ack returns.
    /// </summary>
    public sealed class VoiceControlClient : IDisposable
    {
        private readonly byte[] _ack = new byte[VoiceProtocol.HeaderSize + 1];
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private readonly SslStream _ssl;
        private readonly TcpClient _tcp;

        private VoiceControlClient(TcpClient tcp, SslStream ssl)
        {
            _tcp = tcp;
            _ssl = ssl;
        }

        /// <summary>Connects and authenticates. Throws <see cref="VoiceRejectedException"/> when the secret is refused.</summary>
        public static Task<VoiceControlClient> ConnectAsync(string host, int port, byte[] controlSecret, RemoteCertificateValidationCallback? certificateValidation, CancellationToken cancellationToken)
        {
            return ConnectAsync(host, port, controlSecret, VoiceClient.DefaultTlsOptions(host, certificateValidation), cancellationToken);
        }

        /// <summary>Same as the callback overload, with full control of the TLS client options. Disposes everything on failure.</summary>
        public static async Task<VoiceControlClient> ConnectAsync(string host, int port, byte[] controlSecret, SslClientAuthenticationOptions tls, CancellationToken cancellationToken)
        {
            TcpClient tcp = new TcpClient();
            SslStream ssl = await VoiceClient.OpenTlsAsync(tcp, host, port, tls, cancellationToken).ConfigureAwait(false);
            VoiceControlClient client = new VoiceControlClient(tcp, ssl);
            try
            {
                return await client.AuthenticateAsync(controlSecret, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogMessage.Warning("Voice control connect failed; connection disposed", ex, ("port", port));
                client.Dispose();
                throw;
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _ssl.Dispose();
            _tcp.Dispose();
            _lock.Dispose();
        }

        /// <summary>Sends one command and returns the server's status.</summary>
        public async Task<VoiceControlStatus> SendAsync(VoiceControlCommand command, CancellationToken cancellationToken)
        {
            byte[] frame = VoiceProtocol.BuildFrame(VoiceFrameType.Control, VoiceControlCodec.Encode(command));
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await _ssl.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
                if (!await VoiceProtocol.ReadExactAsync(_ssl, _ack, 0, _ack.Length, cancellationToken).ConfigureAwait(false))
                {
                    return VoiceControlStatus.Unknown;
                }
                if ((VoiceFrameType)_ack[0] != VoiceFrameType.ControlAck)
                {
                    return VoiceControlStatus.Unknown;
                }
                return (VoiceControlStatus)_ack[VoiceProtocol.HeaderSize];
            }
            finally
            {
                _lock.Release();
            }
        }

        private async Task<VoiceControlClient> AuthenticateAsync(byte[] controlSecret, CancellationToken cancellationToken)
        {
            VoiceControlClient client = this;
            SslStream ssl = _ssl;
            await ssl.WriteAsync(VoiceProtocol.BuildFrame(VoiceFrameType.ControlHello, controlSecret), cancellationToken).ConfigureAwait(false);
            if (!await VoiceProtocol.ReadExactAsync(ssl, client._ack, 0, VoiceProtocol.HeaderSize, cancellationToken).ConfigureAwait(false))
            {
                throw new VoiceRejectedException(VoiceCloseReason.None);
            }
            int length = (client._ack[1] << 8) | client._ack[2];
            if ((VoiceFrameType)client._ack[0] == VoiceFrameType.HelloOk && length == 0)
            {
                return client;
            }
            VoiceCloseReason reason = VoiceCloseReason.None;
            if ((VoiceFrameType)client._ack[0] == VoiceFrameType.Closing && length == 1
                && await VoiceProtocol.ReadExactAsync(ssl, client._ack, VoiceProtocol.HeaderSize, 1, cancellationToken).ConfigureAwait(false))
            {
                reason = (VoiceCloseReason)client._ack[VoiceProtocol.HeaderSize];
            }
            throw new VoiceRejectedException(reason);
        }
    }
}
