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
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>One frame read by <see cref="VoiceClient.ReceiveAsync"/>. Opus bytes live in the caller's buffer.</summary>
    public struct VoiceReceivedFrame
    {
        /// <summary>Why the server closed (Closing only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public VoiceCloseReason CloseReason { get; set; }

        /// <summary>Encrypted media payload bytes (MediaOut only, 0 otherwise).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int MediaLength { get; set; }

        /// <summary>Offset of the encrypted media payload in the buffer (MediaOut only, 0 otherwise).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MediaOffset { get; set; }

        /// <summary>False when the stream ended or the frame was malformed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Ok { get; set; }

        /// <summary>Opus bytes (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int OpusLength { get; set; }

        /// <summary>Offset of the Opus packet in the buffer (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int OpusOffset { get; set; }

        /// <summary>Server-stamped sender (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? SenderId { get; set; }

        /// <summary>Sender's sequence number (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public uint Sequence { get; set; }

        /// <summary>AudioOut, Pong, Closing or HelloOk.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public VoiceFrameType Type { get; set; }
    }

    /// <summary>
    /// Minimal voice protocol client (TLS, framing, send audio and media, receive frames). The launcher builds Opus, video
    /// capture, jitter buffering and mixing on top of it; the load client uses it for the spike measurements.
    /// </summary>
    public sealed class VoiceClient : IDisposable
    {
        private readonly byte[] _header = new byte[VoiceProtocol.HeaderSize];
        private readonly byte[] _sendBuffer = new byte[VoiceProtocol.HeaderSize + VoiceProtocol.MaxAudioPayload];
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly SslStream _ssl;
        private readonly TcpClient _tcp;
        private byte[]? _mediaSendBuffer;

        private VoiceClient(TcpClient tcp, SslStream ssl)
        {
            _tcp = tcp;
            _ssl = ssl;
        }

        /// <summary>
        /// Connects, completes TLS (validated by the callback, or by the system trust store when the callback is null),
        /// sends the token and waits for HelloOk. Returns the client, or throws <see cref="VoiceRejectedException"/> with the
        /// server's close reason.
        /// </summary>
        public static Task<VoiceClient> ConnectAsync(string host, int port, string token, RemoteCertificateValidationCallback? certificateValidation, CancellationToken cancellationToken)
        {
            return ConnectAsync(host, port, token, DefaultTlsOptions(host, certificateValidation), cancellationToken);
        }

        /// <summary>
        /// Same as the callback overload, with full control of the TLS client options (target host, validation callback,
        /// session resumption). Throws <see cref="VoiceRejectedException"/> with the server's close reason. On any failure the
        /// socket and TLS stream are disposed before the exception leaves.
        /// </summary>
        public static async Task<VoiceClient> ConnectAsync(string host, int port, string token, SslClientAuthenticationOptions tls, CancellationToken cancellationToken)
        {
            TcpClient tcp = new TcpClient();
            SslStream ssl = await OpenTlsAsync(tcp, host, port, tls, cancellationToken).ConfigureAwait(false);
            VoiceClient client = new VoiceClient(tcp, ssl);
            try
            {
                byte[] tokenBytes = Encoding.ASCII.GetBytes(token);
                await ssl.WriteAsync(VoiceProtocol.BuildFrame(VoiceFrameType.Hello, tokenBytes), cancellationToken).ConfigureAwait(false);
                byte[] buffer = new byte[VoiceProtocol.MaxAudioOutPayload];
                VoiceReceivedFrame frame = await client.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (!frame.Ok || frame.Type != VoiceFrameType.HelloOk)
                {
                    throw new VoiceRejectedException(frame.CloseReason);
                }
                return client;
            }
            catch (Exception ex)
            {
                LogMessage.Warning("Voice client join failed; connection disposed", ex, ("port", port));
                client.Dispose();
                throw;
            }
        }

        /// <summary>TLS 1.2 or 1.3 options for host with the given validation callback (null means the system trust store).</summary>
        public static SslClientAuthenticationOptions DefaultTlsOptions(string host, RemoteCertificateValidationCallback? certificateValidation)
        {
            SslClientAuthenticationOptions tls = new SslClientAuthenticationOptions();
            tls.TargetHost = host;
            tls.EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
            tls.RemoteCertificateValidationCallback = certificateValidation;
            return tls;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _ssl.Dispose();
            _tcp.Dispose();
            _sendLock.Dispose();
        }

        /// <summary>
        /// Reads the next frame into buffer (at least <see cref="VoiceProtocol.MaxMediaOutPayload"/> bytes for media).
        /// Returns Ok = false on end of stream or a malformed frame; never trusts the server's lengths blindly.
        /// </summary>
        public async Task<VoiceReceivedFrame> ReceiveAsync(byte[] buffer, CancellationToken cancellationToken)
        {
            VoiceReceivedFrame frame = new VoiceReceivedFrame();
            if (!await VoiceProtocol.ReadExactAsync(_ssl, _header, 0, VoiceProtocol.HeaderSize, cancellationToken).ConfigureAwait(false))
            {
                return frame;
            }
            frame.Type = (VoiceFrameType)_header[0];
            int length = (_header[1] << 8) | _header[2];
            if (length > buffer.Length || length > VoiceProtocol.MaxMediaOutPayload)
            {
                return frame;
            }
            if (!await VoiceProtocol.ReadExactAsync(_ssl, buffer, 0, length, cancellationToken).ConfigureAwait(false))
            {
                return frame;
            }
            return ParseFrame(frame, buffer, length);
        }

        /// <summary>Sends one Opus packet (1 to 1275 bytes) with its sequence number.</summary>
        public async Task SendAudioAsync(uint sequence, ReadOnlyMemory<byte> opus, CancellationToken cancellationToken)
        {
            if (opus.Length < 1 || opus.Length > VoiceProtocol.MaxOpusBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(opus), "Opus packet must be 1 to 1275 bytes.");
            }
            await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                int payloadLength = VoiceProtocol.SequenceSize + opus.Length;
                VoiceProtocol.WriteHeader(_sendBuffer, VoiceFrameType.Audio, payloadLength);
                BinaryPrimitives.WriteUInt32BigEndian(_sendBuffer.AsSpan(VoiceProtocol.HeaderSize, 4), sequence);
                opus.Span.CopyTo(_sendBuffer.AsSpan(VoiceProtocol.HeaderSize + VoiceProtocol.SequenceSize));
                await _ssl.WriteAsync(_sendBuffer.AsMemory(0, VoiceProtocol.HeaderSize + payloadLength), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        /// Sends one encrypted media fragment (see <see cref="Media.MediaCipher"/>) in a single Media frame.
        /// </summary>
        /// <param name="mediaPayload">A payload that satisfies <see cref="VoiceProtocol.IsValidMediaPayload"/>.</param>
        /// <param name="cancellationToken">Cancels the send.</param>
        /// <exception cref="ArgumentException">The payload is not a valid media payload.</exception>
        public async Task SendMediaAsync(ReadOnlyMemory<byte> mediaPayload, CancellationToken cancellationToken)
        {
            if (!VoiceProtocol.IsValidMediaPayload(mediaPayload.Span))
            {
                throw new ArgumentException("The media payload is not a valid media fragment.", nameof(mediaPayload));
            }
            await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_mediaSendBuffer == null)
                {
                    _mediaSendBuffer = new byte[VoiceProtocol.HeaderSize + VoiceProtocol.MaxMediaPayload];
                }
                VoiceProtocol.WriteHeader(_mediaSendBuffer, VoiceFrameType.Media, mediaPayload.Length);
                mediaPayload.Span.CopyTo(_mediaSendBuffer.AsSpan(VoiceProtocol.HeaderSize));
                await _ssl.WriteAsync(_mediaSendBuffer.AsMemory(0, VoiceProtocol.HeaderSize + mediaPayload.Length), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>Sends a keepalive ping (payload up to 16 bytes).</summary>
        public async Task SendPingAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
        {
            byte[] frame = VoiceProtocol.BuildFrame(VoiceFrameType.Ping, payload.Span);
            await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await _ssl.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>Connects TCP and completes TLS. On failure the stream and socket are disposed, then the exception rethrown.</summary>
        internal static async Task<SslStream> OpenTlsAsync(TcpClient tcp, string host, int port, SslClientAuthenticationOptions tls, CancellationToken cancellationToken)
        {
            SslStream? ssl = null;
            try
            {
                tcp.NoDelay = true;
                await tcp.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
                ssl = new SslStream(tcp.GetStream(), false);
                await ssl.AuthenticateAsClientAsync(tls, cancellationToken).ConfigureAwait(false);
                return ssl;
            }
            catch (Exception ex)
            {
                LogMessage.Warning("Voice TLS connect failed; socket disposed", ex, ("port", port));
                if (ssl != null)
                {
                    await ssl.DisposeAsync().ConfigureAwait(false);
                }
                tcp.Dispose();
                throw;
            }
        }

        private static VoiceReceivedFrame ParseFrame(VoiceReceivedFrame frame, byte[] buffer, int length)
        {
            switch (frame.Type)
            {
                case VoiceFrameType.AudioOut:
                {
                    int idLength;
                    uint sequence;
                    int opusOffset;
                    if (!VoiceProtocol.TryParseAudioOut(buffer.AsSpan(0, length), out idLength, out sequence, out opusOffset))
                    {
                        return frame;
                    }
                    frame.SenderId = Encoding.ASCII.GetString(buffer, 1, idLength);
                    frame.Sequence = sequence;
                    frame.OpusOffset = opusOffset;
                    frame.OpusLength = length - opusOffset;
                    frame.Ok = true;
                    return frame;
                }
                case VoiceFrameType.MediaOut:
                {
                    int idLength;
                    int clientOffset;
                    if (!VoiceProtocol.TryParseMediaOut(buffer.AsSpan(0, length), out idLength, out clientOffset))
                    {
                        return frame;
                    }
                    frame.SenderId = Encoding.ASCII.GetString(buffer, 1, idLength);
                    frame.MediaOffset = clientOffset;
                    frame.MediaLength = length - clientOffset;
                    frame.Ok = true;
                    return frame;
                }
                case VoiceFrameType.Closing:
                    frame.CloseReason = length == 1 ? (VoiceCloseReason)buffer[0] : VoiceCloseReason.None;
                    frame.Ok = length == 1;
                    return frame;
                case VoiceFrameType.HelloOk:
                case VoiceFrameType.Pong:
                    frame.OpusLength = length;
                    frame.Ok = true;
                    return frame;
                default:
                    return frame;
            }
        }
    }

    /// <summary>The server refused a voice or control connection; <see cref="Reason"/> says why.</summary>
    public sealed class VoiceRejectedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public VoiceRejectedException(VoiceCloseReason reason) : base("Voice server refused the connection: " + reason.ToString())
        {
            Reason = reason;
        }

        /// <summary>The server's close reason (None when the stream just ended).</summary>
        public VoiceCloseReason Reason { get; }
    }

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
