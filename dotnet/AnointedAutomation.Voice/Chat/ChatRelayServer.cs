// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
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

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// The chat relay's device sign-in layer: one TLS over TCP listener that accepts only relay tokens minted for one
    /// account and one device. The token's user id is the account subject and its room id is the device id. A connection
    /// sends <see cref="ChatFrameType.Hello"/> first, then <see cref="ChatFrameType.PublishBundle"/> with the device's
    /// identity key; the first key of a device id is pinned and a later, different key is refused with
    /// <see cref="ChatStatus.IdentityMismatch"/>. A second connection of the same device id replaces the first (whatever
    /// account it authenticated as) and a host logout closes every device of one account through
    /// <see cref="DisconnectAccount"/>. Identity keys are made on the device and never leave it; the relay keeps no token,
    /// no private key and no message content.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The room id of an accepted token must pass <see cref="ChatDeviceTokens.IsValidDeviceId"/>. A voice room token is
    /// signed with the same secret by the same host, so without the shape check a voice room id such as <c>party:abc</c>
    /// would authenticate as a chat device. A token that fails the check is closed with
    /// <see cref="VoiceCloseReason.AuthFailed"/> before any connection is registered.
    /// </para>
    /// <para>
    /// Identity key pins are never evicted, on purpose: a pin must outlive every reconnect, replacement and account
    /// switch, so forgetting one would let another identity key take over that device. The pin table therefore keeps one
    /// 32 byte key plus its device id per device id seen since <see cref="Start"/>, for the lifetime of the instance.
    /// Memory grows only with distinct device ids (about 100 bytes each, never with messages or tokens), and a host that
    /// wants to drop pins of devices it no longer knows creates a new server. The live connection table, by contrast,
    /// only ever holds connected devices.
    /// </para>
    /// </remarks>
    public sealed class ChatRelayServer : IDisposable
    {
        private readonly ChatRelayOptions _options;
        private readonly X509Certificate2 _certificate;
        private readonly VoiceTokenValidator _validator;
        private readonly ConcurrentDictionary<string, ChatRelayConnection> _devices = new ConcurrentDictionary<string, ChatRelayConnection>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, byte[]> _identityKeys = new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<IPAddress, int> _perAddress = new ConcurrentDictionary<IPAddress, int>();
        private readonly object _pinLock = new object();
        private readonly CancellationTokenSource _stopCts = new CancellationTokenSource();
        private TcpListener? _listener;
        private Task? _acceptTask;
        private long _nextConnectionId;
        private int _open;

        /// <summary>Creates a relay. Throws on invalid options, a null certificate or a null validator.</summary>
        public ChatRelayServer(ChatRelayOptions options, X509Certificate2 certificate, VoiceTokenValidator validator)
        {
            if (options == null) { throw new ArgumentNullException(nameof(options)); }
            if (certificate == null) { throw new ArgumentNullException(nameof(certificate)); }
            if (validator == null) { throw new ArgumentNullException(nameof(validator)); }
            options.Validate();
            _options = options;
            _certificate = certificate;
            _validator = validator;
            Metrics = new ChatMetrics();
        }

        /// <summary>Counters for the host's /metrics endpoint (no ids and no content).</summary>
        public ChatMetrics Metrics { get; }

        /// <summary>The bound port (useful when <see cref="ChatRelayOptions.Port"/> is 0).</summary>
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
                    throw new InvalidOperationException("The chat relay is not started.");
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
            LogMessage.Info("Chat relay listening", ("port", LocalPort));
        }

        /// <summary>Stops accepting and closes every device connection.</summary>
        public async Task StopAsync()
        {
            _stopCts.Cancel();
            Listener.Stop();
            CloseAll(VoiceCloseReason.ServerShutdown);
            if (_acceptTask == null)
            {
                throw new InvalidOperationException("The chat relay is not started.");
            }
            await _acceptTask.ConfigureAwait(false);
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

        /// <summary>
        /// Closes every live device of one account with <see cref="VoiceCloseReason.Invalidated"/> and returns how many
        /// connections this call closed. Unknown accounts and repeated calls return 0. It does not delete stored data and it
        /// does not revoke tokens: the host refuses to mint new tokens for the account, and any token already issued expires
        /// within <see cref="ChatDeviceTokens.RelayTokenLifetimeSeconds"/> seconds. Logs the account subject and the count at
        /// Information level, never a token.
        /// </summary>
        public int DisconnectAccount(string accountSubject)
        {
            if (accountSubject == null)
            {
                throw new ArgumentNullException(nameof(accountSubject));
            }
            int closed = 0;
            foreach (KeyValuePair<string, ChatRelayConnection> pair in _devices)
            {
                ChatRelayConnection connection = pair.Value;
                if (string.Equals(connection.AccountSubject, accountSubject, StringComparison.Ordinal) && connection.Close(VoiceCloseReason.Invalidated))
                {
                    closed++;
                }
            }
            LogMessage.Info("Chat relay account disconnected", ("accountSubject", accountSubject), ("devices", closed));
            return closed;
        }

        private void CloseAll(VoiceCloseReason reason)
        {
            foreach (KeyValuePair<string, ChatRelayConnection> pair in _devices)
            {
                pair.Value.Close(reason);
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
                LogMessage.Warning("Chat relay accept loop stopped", ex, ("port", _options.Port));
            }
            catch (SocketException ex)
            {
                LogMessage.Error("Chat relay accept loop failed", ex, ("port", _options.Port));
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Chat relay listener disposed", ex, ("port", _options.Port));
            }
        }

        private async Task HandleSocketAsync(Socket socket)
        {
            long connectionId = Interlocked.Increment(ref _nextConnectionId);
            IPEndPoint? remote = socket.RemoteEndPoint as IPEndPoint;
            if (remote == null)
            {
                LogMessage.Warning("Chat relay connection refused: no remote endpoint", ("connectionId", connectionId));
                socket.Dispose();
                return;
            }
            IPAddress address = remote.Address;
            int open = Interlocked.Increment(ref _open);
            int fromAddress = _perAddress.AddOrUpdate(address, 1, (key, value) => value + 1);
            try
            {
                if (open > _options.MaxConnections || fromAddress > _options.MaxConnectionsPerAddress)
                {
                    LogMessage.Warning("Chat relay connection refused: cap reached", ("connectionId", connectionId));
                    socket.Dispose();
                    return;
                }
                socket.NoDelay = true;
                await HandleAuthenticatedAsync(connectionId, socket).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogMessage.Error("Chat relay connection failed unexpectedly", ex, ("connectionId", connectionId));
            }
            finally
            {
                Interlocked.Decrement(ref _open);
                int left = _perAddress.AddOrUpdate(address, 0, (key, value) => value - 1);
                if (left <= 0)
                {
                    _perAddress.TryRemove(new KeyValuePair<IPAddress, int>(address, 0));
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
                    ChatFrameType type = (ChatFrameType)header[0];
                    int length = (header[1] << 8) | header[2];
                    if (type != ChatFrameType.Hello || length < 1 || length > VoiceProtocol.MaxTokenBytes)
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Chat relay first frame rejected", ("connectionId", connectionId), ("frameType", (int)header[0]));
                        await SendClosingAsync(ssl, VoiceCloseReason.ProtocolViolation, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    byte[] payload = new byte[length];
                    if (!await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, preAuth.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                    VoiceToken? token;
                    VoiceTokenError error = _validator.Validate(Encoding.ASCII.GetString(payload), DateTimeOffset.UtcNow, out token);
                    if (error != VoiceTokenError.None || token == null)
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Chat relay token rejected", ("connectionId", connectionId), ("error", error.ToString()));
                        await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    if (!ChatDeviceTokens.IsValidDeviceId(token.RoomId))
                    {
                        Metrics.CountAuthFailure();
                        LogMessage.Warning("Chat relay token rejected: the room id is not a chat device id", ("connectionId", connectionId));
                        await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, preAuth.Token).ConfigureAwait(false);
                        return;
                    }
                    ChatRelayConnection connection = new ChatRelayConnection(this, connectionId, token, ssl, _options, Metrics);
                    connection.EnqueueStatus(ChatFrameType.HelloOk, ChatStatus.Ok);
                    ChatRelayConnection? previous = Register(connection);
                    if (previous != null)
                    {
                        previous.Close(VoiceCloseReason.Replaced);
                    }
                    handedOff = true;
                    Metrics.ConnectionOpened();
                    LogMessage.Info("Chat relay device connected", ("connectionId", connectionId), ("accountSubject", token.UserId), ("deviceId", token.RoomId));
                    try
                    {
                        await connection.RunAsync(Forget).ConfigureAwait(false);
                    }
                    finally
                    {
                        Metrics.ConnectionClosed();
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                Metrics.CountAuthFailure();
                LogMessage.Warning("Chat relay connection pre-auth timed out or server stopped", ex, ("connectionId", connectionId));
            }
            catch (AuthenticationException ex)
            {
                Metrics.CountAuthFailure();
                LogMessage.Warning("Chat relay TLS handshake failed", ex, ("connectionId", connectionId));
            }
            catch (IOException ex)
            {
                LogMessage.Warning("Chat relay connection I/O failed", ex, ("connectionId", connectionId));
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Chat relay connection disposed", ex, ("connectionId", connectionId));
            }
            finally
            {
                if (!handedOff)
                {
                    ssl.Dispose();
                }
            }
        }

        /// <summary>
        /// Pins the device's identity key on the first publish of that device id and refuses a different key afterwards, so
        /// the pin survives reconnects, replacements and account switches. The comparison is constant time. Returns Ok or
        /// <see cref="ChatStatus.IdentityMismatch"/>.
        /// </summary>
        internal ChatStatus PublishIdentityKey(string deviceId, ReadOnlySpan<byte> identityKey)
        {
            lock (_pinLock)
            {
                byte[]? pinned;
                if (_identityKeys.TryGetValue(deviceId, out pinned))
                {
                    if (CryptographicOperations.FixedTimeEquals(pinned, identityKey))
                    {
                        Metrics.CountBundlePublished();
                        return ChatStatus.Ok;
                    }
                    Metrics.CountIdentityMismatch();
                    return ChatStatus.IdentityMismatch;
                }
                _identityKeys[deviceId] = identityKey.ToArray();
                Metrics.CountBundlePublished();
                return ChatStatus.Ok;
            }
        }

        /// <summary>
        /// Makes the connection the current one for its device id and returns the connection it replaced, if any. The
        /// device id is unique per installation, so a new account on the same device replaces the old connection.
        /// </summary>
        private ChatRelayConnection? Register(ChatRelayConnection connection)
        {
            while (true)
            {
                ChatRelayConnection? existing;
                if (!_devices.TryGetValue(connection.DeviceId, out existing))
                {
                    if (_devices.TryAdd(connection.DeviceId, connection))
                    {
                        return null;
                    }
                    continue;
                }
                if (_devices.TryUpdate(connection.DeviceId, connection, existing))
                {
                    return existing;
                }
            }
        }

        private void Forget(ChatRelayConnection connection)
        {
            _devices.TryRemove(new KeyValuePair<string, ChatRelayConnection>(connection.DeviceId, connection));
        }

        private static async Task SendClosingAsync(Stream stream, VoiceCloseReason reason, CancellationToken cancellationToken)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + 1];
            frame[0] = (byte)ChatFrameType.Closing;
            BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(1, 2), 1);
            frame[VoiceProtocol.HeaderSize] = (byte)reason;
            await stream.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
        }
    }
}
