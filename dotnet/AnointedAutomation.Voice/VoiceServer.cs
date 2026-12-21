// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// The voice server: one TLS over TCP listener (for hosts that do not allow inbound UDP) for both voice clients
    /// and the host API control channel. The first frame decides the role: Hello (signed token) for a client, ControlHello
    /// (shared secret) for the host API. Rooms are opaque ids from the host API, so one server serves any host app.
    /// </summary>
    public sealed class VoiceServer : IDisposable
    {
        private readonly VoiceServerOptions _options;
        private readonly X509Certificate2 _certificate;
        private readonly VoiceTokenValidator _validator;
        private readonly byte[] _controlSecretHash;
        private readonly ConcurrentDictionary<IPAddress, int> _perAddress = new ConcurrentDictionary<IPAddress, int>();
        private readonly CancellationTokenSource _stopCts = new CancellationTokenSource();
        private TcpListener? _listener;
        private Task? _acceptTask;
        private Task? _sweepTask;
        private long _nextConnectionId;
        private int _open;

        /// <summary>Creates a server. Throws on invalid options or a control secret outside 32 to 256 bytes.</summary>
        public VoiceServer(VoiceServerOptions options, X509Certificate2 certificate, VoiceTokenValidator validator, byte[] controlSecret)
        {
            if (options == null) { throw new ArgumentNullException(nameof(options)); }
            if (certificate == null) { throw new ArgumentNullException(nameof(certificate)); }
            if (validator == null) { throw new ArgumentNullException(nameof(validator)); }
            if (controlSecret == null || controlSecret.Length < VoiceProtocol.MinControlSecretBytes || controlSecret.Length > VoiceProtocol.MaxControlSecretBytes)
            {
                throw new ArgumentException("The control secret must be 32 to 256 bytes.", nameof(controlSecret));
            }
            options.Validate();
            _options = options;
            _certificate = certificate;
            _validator = validator;
            _controlSecretHash = SHA256.HashData(controlSecret);
            Metrics = new VoiceMetrics();
            Registry = new VoiceRegistry(options, Metrics);
        }

        /// <summary>Counters for /metrics.</summary>
        public VoiceMetrics Metrics { get; }

        /// <summary>Rooms and connections.</summary>
        public VoiceRegistry Registry { get; }

        /// <summary>The bound port (useful when <see cref="VoiceServerOptions.Port"/> is 0).</summary>
        public int LocalPort
        {
            get { return ((IPEndPoint)Listener.LocalEndpoint).Port; }
        }

        private TcpListener Listener
        {
            get
            {
                if (_listener == null)
                {
                    throw new InvalidOperationException("The voice server is not started.");
                }
                return _listener;
            }
        }

        /// <summary>Starts listening on all addresses (IPv4 and IPv6).</summary>
        public void Start()
        {
            if (Socket.OSSupportsIPv6)
            {
                _listener = new TcpListener(IPAddress.IPv6Any, _options.Port);
                _listener.Server.DualMode = true;
            }
            else
            {
                _listener = new TcpListener(IPAddress.Any, _options.Port);
            }
            _listener.Start();
            _acceptTask = AcceptLoopAsync();
            _sweepTask = SweepLoopAsync();
            LogMessage.Info("Voice server listening", new (string Key, object? Value)[] { ("port", LocalPort) });
        }

        /// <summary>Stops accepting and closes every connection.</summary>
        public async Task StopAsync()
        {
            _stopCts.Cancel();
            Listener.Stop();
            Registry.CloseAll(VoiceCloseReason.ServerShutdown);
            if (_acceptTask == null || _sweepTask == null)
            {
                throw new InvalidOperationException("The voice server is not started.");
            }
            await _acceptTask.ConfigureAwait(false);
            await _sweepTask.ConfigureAwait(false);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _stopCts.Cancel();
            if (_listener != null)
            {
                _listener.Stop();
            }
        }

        private async Task AcceptLoopAsync()
        {
            try
            {
                while (!_stopCts.IsCancellationRequested)
                {
                    Socket socket = await Listener.AcceptSocketAsync(_stopCts.Token).ConfigureAwait(false);
                    _ = HandleSocketAsync(socket);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Voice accept loop stopped", ex, new (string Key, object? Value)[] { ("port", _options.Port) });
            }
            catch (SocketException ex)
            {
                LogMessage.Error("Voice accept loop failed", ex, new (string Key, object? Value)[] { ("port", _options.Port) });
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Voice listener disposed", ex, new (string Key, object? Value)[] { ("port", _options.Port) });
            }
        }

        private async Task SweepLoopAsync()
        {
            try
            {
                using (PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(30)))
                {
                    while (await timer.WaitForNextTickAsync(_stopCts.Token).ConfigureAwait(false))
                    {
                        int evicted = Registry.SweepEmptyRooms();
                        if (evicted > 0)
                        {
                            LogMessage.Info("Voice empty rooms evicted", new (string Key, object? Value)[] { ("evicted", evicted), ("rooms", Registry.RoomCount) });
                        }
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Voice room sweep stopped", ex, new (string Key, object? Value)[] { ("port", _options.Port) });
            }
        }

        internal async Task HandleSocketAsync(Socket socket)
        {
            long connectionId = Interlocked.Increment(ref _nextConnectionId);
            IPEndPoint? remote = socket.RemoteEndPoint as IPEndPoint;
            if (remote == null)
            {
                LogMessage.Warning("Voice connection refused: no remote endpoint", new (string Key, object? Value)[] { ("connectionId", connectionId) });
                socket.Dispose();
                return;
            }
            IPAddress address = remote.Address;
            int open = Interlocked.Increment(ref _open);
            int fromAddress = _perAddress.AddOrUpdate(address, 1, (key, value) => value + 1);
            Metrics.ConnectionOpened();
            try
            {
                if (open > _options.MaxConnections || fromAddress > _options.MaxConnectionsPerAddress)
                {
                    LogMessage.Warning("Voice connection refused: cap reached", new (string Key, object? Value)[] { ("connectionId", connectionId) });
                    socket.Dispose();
                    return;
                }
                socket.NoDelay = true;
                await HandleAuthenticatedAsync(connectionId, socket).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogMessage.Error("Voice connection failed unexpectedly", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            finally
            {
                Metrics.ConnectionClosed();
                Interlocked.Decrement(ref _open);
                int left = _perAddress.AddOrUpdate(address, 0, (key, value) => value - 1);
                if (left <= 0)
                {
                    _perAddress.TryRemove(new System.Collections.Generic.KeyValuePair<IPAddress, int>(address, 0));
                }
            }
        }

        private async Task HandleAuthenticatedAsync(long connectionId, Socket socket)
        {
            SslStream ssl = new SslStream(new NetworkStream(socket, true), false);
            bool handedOff = false;
            try
            {
                using (CancellationTokenSource preAuth = CancellationTokenSource.CreateLinkedTokenSource(_stopCts.Token))
                {
                    preAuth.CancelAfter(_options.PreAuthTimeout);
                    SslServerAuthenticationOptions tls = new SslServerAuthenticationOptions();
                    tls.ServerCertificate = _certificate;
                    tls.ClientCertificateRequired = false;
                    tls.EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
                    await ssl.AuthenticateAsServerAsync(tls, preAuth.Token).ConfigureAwait(false);

                    byte[] header = new byte[VoiceProtocol.HeaderSize];
                    if (!await VoiceProtocol.ReadExactAsync(ssl, header, 0, VoiceProtocol.HeaderSize, preAuth.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                    VoiceFrameType type = (VoiceFrameType)header[0];
                    int length = (header[1] << 8) | header[2];
                    if ((type != VoiceFrameType.Hello && type != VoiceFrameType.ControlHello) || length < 1 || length > VoiceProtocol.MaxClientPayload(type))
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Voice first frame rejected", new (string Key, object? Value)[] { ("connectionId", connectionId), ("frameType", (int)header[0]) });
                        await SendClosingAsync(ssl, VoiceCloseReason.ProtocolViolation, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    byte[] payload = new byte[length];
                    if (!await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, preAuth.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                    if (type == VoiceFrameType.ControlHello)
                    {
                        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(payload), _controlSecretHash))
                        {
                            Metrics.CountAuthFailure();
                            LogMessage.Warning("Voice control secret rejected", new (string Key, object? Value)[] { ("connectionId", connectionId) });
                            await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, preAuth.Token).ConfigureAwait(false);
                            return;
                        }
                        byte[] controlHelloOk = VoiceProtocol.BuildFrame(VoiceFrameType.HelloOk, ReadOnlySpan<byte>.Empty);
                        await ssl.WriteAsync(controlHelloOk, preAuth.Token).ConfigureAwait(false);
                        Metrics.CountBytesOut(controlHelloOk.Length);
                        handedOff = true;
                        LogMessage.Info("Voice control channel opened", new (string Key, object? Value)[] { ("connectionId", connectionId) });
                        await RunControlAsync(connectionId, ssl).ConfigureAwait(false);
                        return;
                    }

                    VoiceToken? token;
                    VoiceTokenError error = _validator.Validate(Encoding.ASCII.GetString(payload), DateTimeOffset.UtcNow, out token);
                    if (error != VoiceTokenError.None || token == null)
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Voice token rejected", new (string Key, object? Value)[] { ("connectionId", connectionId), ("error", error.ToString()) });
                        await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    VoiceClientConnection connection = new VoiceClientConnection(connectionId, token, ssl, _options, Metrics);
                    connection.Enqueue(VoiceProtocol.BuildFrame(VoiceFrameType.HelloOk, ReadOnlySpan<byte>.Empty));
                    VoiceCloseReason rejectReason;
                    VoiceRoom? room = Registry.Admit(connection, token.IssuedAtUnixSeconds, out rejectReason);
                    if (room == null)
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Voice join rejected", new (string Key, object? Value)[] { ("connectionId", connectionId), ("userId", token.UserId), ("reason", rejectReason.ToString()) });
                        await SendClosingAsync(ssl, rejectReason, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    handedOff = true;
                    LogMessage.Info("Voice client joined", new (string Key, object? Value)[] { ("connectionId", connectionId), ("userId", token.UserId), ("roomId", token.RoomId) });
                    await connection.RunAsync(room, Registry).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException ex)
            {
                Metrics.CountAuthFailure();
                LogMessage.Warning("Voice connection pre-auth timed out or server stopped", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            catch (AuthenticationException ex)
            {
                Metrics.CountAuthFailure();
                LogMessage.Warning("Voice TLS handshake failed", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            catch (IOException ex)
            {
                LogMessage.Warning("Voice connection I/O failed", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Voice connection disposed", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            finally
            {
                if (!handedOff)
                {
                    ssl.Dispose();
                }
            }
        }

        private async Task RunControlAsync(long connectionId, SslStream ssl)
        {
            byte[] header = new byte[VoiceProtocol.HeaderSize];
            byte[] payload = new byte[VoiceProtocol.MaxPayload];
            byte[] ack = new byte[VoiceProtocol.HeaderSize + 1];
            VoiceProtocol.WriteHeader(ack, VoiceFrameType.ControlAck, 1);
            try
            {
                while (true)
                {
                    if (!await VoiceProtocol.ReadExactAsync(ssl, header, 0, VoiceProtocol.HeaderSize, _stopCts.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                    int length = (header[1] << 8) | header[2];
                    if ((VoiceFrameType)header[0] != VoiceFrameType.Control)
                    {
                        LogMessage.Warning("Voice control frame type rejected", new (string Key, object? Value)[] { ("connectionId", connectionId), ("frameType", (int)header[0]) });
                        return;
                    }
                    if (!await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, _stopCts.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                    VoiceControlCommand? command;
                    VoiceControlStatus status;
                    if (VoiceControlCodec.TryDecode(payload.AsSpan(0, length), out command))
                    {
                        status = Registry.Apply(command, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    }
                    else
                    {
                        status = VoiceControlStatus.Malformed;
                        LogMessage.Warning("Voice control command malformed", new (string Key, object? Value)[] { ("connectionId", connectionId), ("length", length) });
                    }
                    ack[VoiceProtocol.HeaderSize] = (byte)status;
                    await ssl.WriteAsync(ack, _stopCts.Token).ConfigureAwait(false);
                    Metrics.CountBytesOut(ack.Length);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Voice control channel stopped", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            catch (IOException ex)
            {
                LogMessage.Warning("Voice control channel I/O failed", ex, new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
            finally
            {
                ssl.Dispose();
                LogMessage.Info("Voice control channel closed", new (string Key, object? Value)[] { ("connectionId", connectionId) });
            }
        }

        private async Task SendClosingAsync(Stream stream, VoiceCloseReason reason, CancellationToken cancellationToken)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + 1];
            VoiceProtocol.WriteHeader(frame, VoiceFrameType.Closing, 1);
            frame[VoiceProtocol.HeaderSize] = (byte)reason;
            await stream.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            Metrics.CountBytesOut(frame.Length);
        }
    }
}
