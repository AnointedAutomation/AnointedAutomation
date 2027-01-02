// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// The end-to-end encrypted chat relay: moves opaque envelopes between authenticated devices over TLS on TCP, using
    /// the voice frame header. It verifies device identities with Ed25519, stamps each send for abuse reporting and never
    /// decrypts, parses or re-encrypts an envelope.
    /// </summary>
    public sealed class ChatRelayServer : IDisposable
    {
        private const int ConnectionQueueCapacity = 256;
        private readonly X509Certificate2 _certificate;
        private readonly ConcurrentDictionary<string, ChatConnection> _connections = new ConcurrentDictionary<string, ChatConnection>(StringComparer.Ordinal);
        private readonly RelayLifetime _lifetime = new RelayLifetime();
        private readonly Func<long> _nowTicks;

        private readonly ChatRelayOptions _options;
        private readonly ConcurrentDictionary<IPAddress, int> _perAddress = new ConcurrentDictionary<IPAddress, int>();
        private readonly System.Threading.Lock _reportGate = new System.Threading.Lock();
        private readonly Dictionary<string, Queue<long>> _reportWindows = new Dictionary<string, Queue<long>>(StringComparer.Ordinal);
        private readonly IChatStore _store;
        private readonly VoiceTokenValidator _validator;
        private long _nextConnectionId;
        private long _nextReportSweepMs;
        private int _open;
        private Task? _acceptTask;
        private TcpListener? _listener;

        /// <summary>Creates a relay. Throws on invalid options, a missing 32 byte franking key or a missing dependency.</summary>
        /// <param name="options">The relay limits. The port and franking key must be set.</param>
        /// <param name="certificate">The TLS certificate.</param>
        /// <param name="validator">The voice token validator; tokens carry the user id and the device id as the room id.</param>
        /// <param name="store">The bundle, queue and report store.</param>
        public ChatRelayServer(ChatRelayOptions options, X509Certificate2 certificate, VoiceTokenValidator validator, IChatStore store)
            : this(options, certificate, validator, store, static () => Stopwatch.GetTimestamp())
        {
        }

        /// <summary>Creates a relay whose send rate limiter uses the supplied tick source, so tests can drive time.</summary>
        /// <param name="options">The relay limits. The port and franking key must be set.</param>
        /// <param name="certificate">The TLS certificate.</param>
        /// <param name="validator">The voice token validator; tokens carry the user id and the device id as the room id.</param>
        /// <param name="store">The bundle, queue and report store.</param>
        /// <param name="nowTicks">The tick source for the send rate limiter; tests supply a fixed clock.</param>
        internal ChatRelayServer(ChatRelayOptions options, X509Certificate2 certificate, VoiceTokenValidator validator, IChatStore store, Func<long> nowTicks)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(certificate);
            ArgumentNullException.ThrowIfNull(validator);
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(nowTicks);
            options.Validate();
            _options = options;
            _certificate = certificate;
            _validator = validator;
            _store = store;
            _nowTicks = nowTicks;
            Metrics = new ChatMetrics();
        }

        /// <summary>The bound port (useful when <see cref="ChatRelayOptions.Port"/> is 0).</summary>
        public int LocalPort
        {
            get { return ((IPEndPoint)Listener.LocalEndpoint).Port; }
        }

        /// <summary>Counters for /metrics.</summary>
        public ChatMetrics Metrics { get; }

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

        /// <summary>
        /// Closes every connection of one account with <see cref="VoiceCloseReason.Invalidated"/>, for a back-channel
        /// logout or an account deletion. Stored bundles and queued messages are kept. The host must also stop issuing
        /// relay tokens for the account, or its devices simply connect again.
        /// </summary>
        /// <param name="accountSubject">The account id, the user id of the relay tokens (the OpenID Connect <c>sub</c>).</param>
        /// <returns>The number of connections closed; 0 for an account with no open connection.</returns>
        public int DisconnectAccount(string accountSubject)
        {
            if (accountSubject == null)
            {
                throw new ArgumentNullException(nameof(accountSubject));
            }

            int closed = _connections.Values.Count(c => string.Equals(c.UserId, accountSubject, StringComparison.Ordinal) && c.Close(VoiceCloseReason.Invalidated));
            LogMessage.Info("Chat account disconnected", (RelayLogFields.UserId, accountSubject), ("closed", closed));
            return closed;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _lifetime.Dispose();
            if (_listener != null)
            {
                _listener.Stop();
            }

            foreach (KeyValuePair<string, ChatConnection> entry in _connections)
            {
                entry.Value.Close(VoiceCloseReason.ServerShutdown);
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

        /// <summary>Stops accepting and closes every connection.</summary>
        public async Task StopAsync()
        {
            await _lifetime.StopAsync().ConfigureAwait(false);
            Listener.Stop();
            foreach (KeyValuePair<string, ChatConnection> entry in _connections)
            {
                entry.Value.Close(VoiceCloseReason.ServerShutdown);
            }

            if (_acceptTask == null)
            {
                throw new InvalidOperationException("The chat relay is not started.");
            }

            await _acceptTask.ConfigureAwait(false);
        }

        internal async Task HandleSocketAsync(Socket socket)
        {
            long connectionId = Interlocked.Increment(ref _nextConnectionId);
            IPEndPoint? remote = socket.RemoteEndPoint as IPEndPoint;
            if (remote == null)
            {
                LogMessage.Warning("Chat connection refused: no remote endpoint", (RelayLogFields.ConnectionId, connectionId));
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
                    LogMessage.Warning("Chat connection refused: cap reached", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
                    socket.Dispose();
                    return;
                }

                socket.NoDelay = true;
                await HandleAuthenticatedAsync(connectionId, socket).ConfigureAwait(false);
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Chat connection failed unexpectedly", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
            }
            finally
            {
                Metrics.ConnectionClosed();
                Interlocked.Decrement(ref _open);
                int left = _perAddress.AddOrUpdate(address, 0, (key, value) => value - 1);
                if (left <= 0)
                {
                    _perAddress.TryRemove(new KeyValuePair<IPAddress, int>(address, 0));
                }
            }
        }

        private async Task AcceptLoopAsync()
        {
            try
            {
                while (!_lifetime.Token.IsCancellationRequested)
                {
                    Socket socket = await Listener.AcceptSocketAsync(_lifetime.Token).ConfigureAwait(false);
                    _ = HandleSocketAsync(socket);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Chat accept loop stopped", ex, ("port", _options.Port));
            }
            catch (SocketException ex)
            {
                LogMessage.Error("Chat accept loop failed", ex, ("port", _options.Port));
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Chat listener disposed", ex, ("port", _options.Port));
            }
        }

        private static byte[] BuildFrame(ChatFrameType type, ReadOnlySpan<byte> payload)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + payload.Length];
            VoiceProtocol.WriteHeader(frame, (VoiceFrameType)(byte)type, payload.Length);
            payload.CopyTo(frame.AsSpan(VoiceProtocol.HeaderSize));
            return frame;
        }

        private async Task<ChatStatus> CheckRecipientsAsync(IReadOnlyList<string> recipients, List<string> known)
        {
            for (int index = 0; index < recipients.Count; index++)
            {
                string? owner = await _store.FindUserOfDeviceAsync(recipients[index], _lifetime.Token).ConfigureAwait(false);
                if (owner == null)
                {
                    return ChatStatus.UnknownRecipient;
                }

                known.Add(recipients[index]);
            }

            Dictionary<string, int> fanOut = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < known.Count; index++)
            {
                int queued;
                fanOut.TryGetValue(known[index], out queued);
                fanOut[known[index]] = queued + 1;
            }

            foreach (KeyValuePair<string, int> recipient in fanOut)
            {
                if (!await _store.CanEnqueueAsync(recipient.Key, recipient.Value, _lifetime.Token).ConfigureAwait(false))
                {
                    return ChatStatus.QueueFull;
                }
            }
            return ChatStatus.Ok;
        }

        private void DeliverIfConnected(string deviceId, ChatQueuedMessage message)
        {
            ChatConnection? recipient;
            if (_connections.TryGetValue(deviceId, out recipient) && !recipient.IsClosed)
            {
                recipient.Enqueue(BuildFrame(ChatFrameType.Deliver, ChatCodec.WriteDeliver(message)));
                Metrics.CountEnvelopeDelivered();
            }
        }

        private async Task DispatchAsync(ChatConnection connection, ChatFrameType type, byte[] payload)
        {
            try
            {
                switch (type)
                {
                    case ChatFrameType.Hello:
                        connection.Close(VoiceCloseReason.ProtocolViolation);
                        return;
                    case ChatFrameType.Ping:
                        if (payload.Length > VoiceProtocol.MaxPingBytes)
                        {
                            connection.Close(VoiceCloseReason.ProtocolViolation);
                            return;
                        }

                        connection.Enqueue(BuildFrame(ChatFrameType.Pong, payload));
                        return;
                    case ChatFrameType.PublishBundle:
                        await HandlePublishAsync(connection, payload).ConfigureAwait(false);
                        return;
                    case ChatFrameType.FetchBundle:
                        await HandleFetchAsync(connection, payload).ConfigureAwait(false);
                        return;
                    case ChatFrameType.Send:
                        await HandleSendAsync(connection, payload).ConfigureAwait(false);
                        return;
                    case ChatFrameType.Ack:
                        await HandleAckAsync(connection, payload).ConfigureAwait(false);
                        return;
                    case ChatFrameType.Report:
                        await HandleReportAsync(connection, payload).ConfigureAwait(false);
                        return;
                    default:
                        connection.Close(VoiceCloseReason.ProtocolViolation);
                        return;
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Chat request cancelled", ex, (RelayLogFields.ConnectionId, connection.Id), (RelayLogFields.UserId, connection.UserId), (RelayLogFields.DeviceId, connection.DeviceId), (RelayLogFields.FrameType, (int)type));
                connection.Close(VoiceCloseReason.ServerShutdown);
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Chat request failed", ex, (RelayLogFields.ConnectionId, connection.Id), (RelayLogFields.UserId, connection.UserId), (RelayLogFields.DeviceId, connection.DeviceId), (RelayLogFields.FrameType, (int)type));
                connection.Close(VoiceCloseReason.ProtocolViolation);
            }
        }

        private async Task HandleAckAsync(ChatConnection connection, byte[] payload)
        {
            byte[] messageId;
            if (!ChatCodec.TryReadAck(payload, out messageId))
            {
                return;
            }

            await _store.AcknowledgeAsync(connection.DeviceId, messageId, _lifetime.Token).ConfigureAwait(false);
        }

        private async Task HandleAuthenticatedAsync(long connectionId, Socket socket)
        {
            SslStream ssl = new SslStream(new NetworkStream(socket, true), false);
            bool handedOff = false;
            VoiceToken? token = null;
            try
            {
                token = await ReadHelloAsync(connectionId, ssl).ConfigureAwait(false);
                if (token == null)
                {
                    return;
                }

                ChatConnection connection = new ChatConnection(connectionId, token.UserId, token.RoomId, ssl, this);
                ChatConnection? replaced = null;
                _connections.AddOrUpdate(token.RoomId, connection, (key, existing) =>
                {
                    replaced = existing;
                    return connection;
                });
                if (replaced != null)
                {
                    LogMessage.Info("Chat device replaced", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, token.UserId), (RelayLogFields.DeviceId, token.RoomId));
                    replaced.Close(VoiceCloseReason.Replaced);
                }

                handedOff = true;
                connection.StartWriter();
                connection.Enqueue(BuildFrame(ChatFrameType.HelloOk, new byte[] { (byte)ChatStatus.Ok }));

                IReadOnlyList<ChatQueuedMessage> backlog = await _store.PeekQueueAsync(token.RoomId, _options.MaxQueuedPerDevice, _lifetime.Token).ConfigureAwait(false);
                connection.EnqueueBacklog(backlog);
                LogMessage.Info("Chat device connected", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, token.UserId), (RelayLogFields.DeviceId, token.RoomId), ("queued", backlog.Count));

                try
                {
                    await RunReadLoopAsync(connection, ssl).ConfigureAwait(false);
                }
                finally
                {
                    connection.Close(VoiceCloseReason.RemoteClosed);
                    _connections.TryRemove(new KeyValuePair<string, ChatConnection>(token.RoomId, connection));
                    LogMessage.Info("Chat device disconnected", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, token.UserId), (RelayLogFields.DeviceId, token.RoomId));
                }
            }
            catch (OperationCanceledException ex)
            {
                if (!handedOff)
                {
                    Metrics.CountAuthFailure();
                    LogMessage.Warning("Chat connection pre-auth timed out or server stopped", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
                    await TrySendClosingAsync(ssl, VoiceCloseReason.AuthTimeout).ConfigureAwait(false);
                }
                else
                {
                    LogMessage.Warning("Chat connection canceled while active", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, token!.UserId), (RelayLogFields.DeviceId, token.RoomId));
                }
            }
            catch (AuthenticationException ex)
            {
                Metrics.CountAuthFailure();
                LogMessage.Warning("Chat TLS handshake failed", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
            }
            catch (IOException ex)
            {
                LogMessage.Warning("Chat connection I/O failed", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Chat connection disposed", ex, (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
            }
            finally
            {
                if (!handedOff)
                {
                    await ssl.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private async Task HandleFetchAsync(ChatConnection connection, byte[] payload)
        {
            int offset = 0;
            if (!ChatCodec.TryReadString(payload, ref offset, out string? userId) || userId == null || offset != payload.Length)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.Malformed, null)));
                return;
            }

            IReadOnlyList<ChatDeviceBundle> bundles = await _store.ClaimBundlesAsync(userId, _lifetime.Token).ConfigureAwait(false);
            if (bundles.Count == 0)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.UnknownRecipient, null)));
                return;
            }

            Metrics.CountBundlesClaimed(bundles.Count);
            connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.Ok, bundles)));
        }

        private async Task HandlePublishAsync(ChatConnection connection, byte[] payload)
        {
            ChatBundle? bundle;
            if (!ChatCodec.TryReadBundle(payload, out bundle) || bundle == null)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.Malformed, null)));
                return;
            }

            if (bundle.OneTimePrekeyIds.Count > _options.OneTimePrekeysPerDeviceMax)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.TooLarge, null)));
                return;
            }

            if (!Ed25519.VerifyStrict(bundle.IdentityKey.Span, bundle.SignedPrekey.Span, bundle.SignedPrekeySignature.Span))
            {
                connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(ChatStatus.BadSignature, null)));
                LogMessage.Warning("Chat bundle signature rejected", (RelayLogFields.ConnectionId, connection.Id), (RelayLogFields.UserId, connection.UserId), (RelayLogFields.DeviceId, connection.DeviceId));
                return;
            }

            ChatStatus status = await _store.PublishBundleAsync(connection.UserId, connection.DeviceId, bundle, _lifetime.Token).ConfigureAwait(false);
            if (status == ChatStatus.Ok)
            {
                Metrics.CountBundlePublished();
            }

            connection.Enqueue(BuildFrame(ChatFrameType.BundleResult, ChatCodec.WriteBundleResult(status, null)));
        }

        private async Task HandleReportAsync(ChatConnection connection, byte[] payload)
        {
            ChatReport? report;
            if (!ChatCodec.TryReadReport(payload, connection.UserId, out report) || report == null)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.ReportResult, ChatCodec.WriteMessageResult(ReadOnlySpan<byte>.Empty, ChatStatus.Malformed)));
                return;
            }

            if (report.Message.Length > _options.MaxReportMessageBytes)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.ReportResult, ChatCodec.WriteMessageResult(report.MessageId.Span, ChatStatus.TooLarge)));
                return;
            }

            bool verified = MessageFranking.VerifyReport(_options.FrankingServerKey, report.Commitment.Span, report.Stamp.Span, new FrankingMetadata { SenderUserId = report.SenderUserId, SenderDeviceId = report.SenderDeviceId, ServerTimeMs = report.ServerTimeMs }, report.MessageId.Span, report.FrankingKey.Span, report.Message.Span);
            if (!verified)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.ReportResult, ChatCodec.WriteMessageResult(report.MessageId.Span, ChatStatus.InvalidReport)));
                LogMessage.Warning("Chat report rejected", (RelayLogFields.ConnectionId, connection.Id), (RelayLogFields.UserId, connection.UserId), (RelayLogFields.DeviceId, connection.DeviceId));
                return;
            }

            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!TakeReportSlot(connection.UserId, nowMs))
            {
                Metrics.CountRateLimited();
                connection.Enqueue(BuildFrame(ChatFrameType.ReportResult, ChatCodec.WriteMessageResult(report.MessageId.Span, ChatStatus.RateLimited)));
                return;
            }

            await _store.SubmitReportAsync(report, _lifetime.Token).ConfigureAwait(false);
            connection.Enqueue(BuildFrame(ChatFrameType.ReportResult, ChatCodec.WriteMessageResult(report.MessageId.Span, ChatStatus.Ok)));
        }

        private async Task HandleSendAsync(ChatConnection connection, byte[] payload)
        {
            byte[] messageId;
            byte[] commitment;
            IReadOnlyList<string> recipients;
            byte[] envelope;
            if (!ChatCodec.TryReadSend(payload, out messageId, out commitment, out recipients, out envelope))
            {
                ReadOnlySpan<byte> malformedId = payload.AsSpan(0, Math.Min(payload.Length, ChatCodec.MessageIdLength));
                connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(malformedId, ChatStatus.Malformed)));
                return;
            }

            if (recipients.Count < 1 || recipients.Count > _options.MaxRecipientsPerSend)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(messageId, ChatStatus.TooManyRecipients)));
                return;
            }

            if (envelope.Length < 1 || envelope.Length > _options.MaxEnvelopeBytes)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(messageId, ChatStatus.TooLarge)));
                return;
            }

            if (!connection.TryTakeSend())
            {
                Metrics.CountRateLimited();
                connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(messageId, ChatStatus.RateLimited)));
                return;
            }

            List<string> known = new List<string>(recipients.Count);
            ChatStatus admission = await CheckRecipientsAsync(recipients, known).ConfigureAwait(false);
            if (admission != ChatStatus.Ok)
            {
                connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(messageId, admission)));
                return;
            }

            long serverTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            byte[] stamp = MessageFranking.ServerStamp(_options.FrankingServerKey, commitment, connection.UserId, connection.DeviceId, messageId, serverTimeMs);
            ChatStatus result = ChatStatus.Ok;
            for (int index = 0; index < known.Count; index++)
            {
                ChatQueuedMessage message = new ChatQueuedMessage(messageId, connection.UserId, connection.DeviceId, serverTimeMs, commitment, stamp, envelope);
                ChatStatus enqueue = await _store.EnqueueAsync(known[index], message, _lifetime.Token).ConfigureAwait(false);
                if (enqueue != ChatStatus.Ok)
                {
                    result = enqueue;
                    break;
                }

                Metrics.CountEnvelopeAccepted();
                Metrics.CountEnvelopeQueued();
                DeliverIfConnected(known[index], message);
            }

            connection.Enqueue(BuildFrame(ChatFrameType.SendResult, ChatCodec.WriteMessageResult(messageId, result)));
        }

        private static bool IsClientFrame(ChatFrameType type)
        {
            return type == ChatFrameType.Ping || type == ChatFrameType.PublishBundle || type == ChatFrameType.FetchBundle
                || type == ChatFrameType.Send || type == ChatFrameType.Ack || type == ChatFrameType.Report;
        }

        private void PruneReportWindows(long oldest, long nowMs)
        {
            if (nowMs < _nextReportSweepMs)
            {
                return;
            }

            _nextReportSweepMs = nowMs + (long)TimeSpan.FromMinutes(1).TotalMilliseconds;
            List<string>? empty = null;
            foreach (KeyValuePair<string, Queue<long>> entry in _reportWindows)
            {
                while (entry.Value.Count > 0 && entry.Value.Peek() <= oldest)
                {
                    entry.Value.Dequeue();
                }

                if (entry.Value.Count == 0)
                {
                    if (empty == null)
                    {
                        empty = new List<string>();
                    }

                    empty.Add(entry.Key);
                }
            }

            if (empty != null)
            {
                for (int index = 0; index < empty.Count; index++)
                {
                    _reportWindows.Remove(empty[index]);
                }
            }
        }

        private async Task<VoiceToken?> ReadHelloAsync(long connectionId, SslStream ssl)
        {
            using (CancellationTokenSource preAuth = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token))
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
                    return null;
                }

                ChatFrameType type = (ChatFrameType)header[0];
                int length = (header[1] << 8) | header[2];
                if (type != ChatFrameType.Hello || length < 1 || length > VoiceProtocol.MaxTokenBytes)
                {
                    Metrics.CountAuthFailure();
                    LogMessage.Warning("Chat first frame rejected", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty), (RelayLogFields.FrameType, (int)header[0]));
                    await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, CancellationToken.None).ConfigureAwait(false);
                    return null;
                }

                byte[] payload = new byte[length];
                if (!await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, preAuth.Token).ConfigureAwait(false))
                {
                    return null;
                }

                VoiceTokenError error = _validator.Validate(Encoding.ASCII.GetString(payload), DateTimeOffset.UtcNow, out VoiceToken? token);
                if (error != VoiceTokenError.None || token == null)
                {
                    Metrics.CountAuthFailure();
                    LogMessage.Warning("Chat token rejected", (RelayLogFields.ConnectionId, connectionId), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty), ("error", error.ToString()));
                    await SendClosingAsync(ssl, VoiceCloseReason.AuthFailed, CancellationToken.None).ConfigureAwait(false);
                    return null;
                }
                return token;
            }
        }

        private async Task RunReadLoopAsync(ChatConnection connection, SslStream ssl)
        {
            byte[] header = new byte[VoiceProtocol.HeaderSize];
            while (!connection.IsClosed)
            {
                ChatFrameType type;
                byte[] payload;
                using (CancellationTokenSource readToken = connection.CreateReadToken(_options.IdleTimeout))
                {
                    bool headerRead = await VoiceProtocol.ReadExactAsync(ssl, header, 0, VoiceProtocol.HeaderSize, readToken.Token).ConfigureAwait(false);
                    if (!headerRead)
                    {
                        return;
                    }

                    type = (ChatFrameType)header[0];
                    int length = (header[1] << 8) | header[2];
                    if (!IsClientFrame(type))
                    {
                        LogMessage.Warning("Chat frame type from client rejected", (RelayLogFields.ConnectionId, connection.Id), (RelayLogFields.UserId, connection.UserId), (RelayLogFields.DeviceId, connection.DeviceId), (RelayLogFields.FrameType, (int)header[0]));
                        connection.Close(VoiceCloseReason.ProtocolViolation);
                        return;
                    }

                    payload = new byte[length];
                    if (length > 0 && !await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, readToken.Token).ConfigureAwait(false))
                    {
                        return;
                    }
                }

                await DispatchAsync(connection, type, payload).ConfigureAwait(false);
            }
        }

        private static async Task SendClosingAsync(Stream stream, VoiceCloseReason reason, CancellationToken cancellationToken)
        {
            byte[] frame = BuildFrame(ChatFrameType.Closing, new byte[] { (byte)reason });
            await stream.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
        }

        private bool TakeReportSlot(string userId, long nowMs)
        {
            long oldest = nowMs - (long)TimeSpan.FromHours(1).TotalMilliseconds;
            lock (_reportGate)
            {
                PruneReportWindows(oldest, nowMs);
                Queue<long>? window;
                if (!_reportWindows.TryGetValue(userId, out window))
                {
                    window = new Queue<long>();
                    _reportWindows[userId] = window;
                }

                while (window.Count > 0 && window.Peek() <= oldest)
                {
                    window.Dequeue();
                }

                if (window.Count >= _options.ReportsPerHour)
                {
                    return false;
                }

                window.Enqueue(nowMs);
                return true;
            }
        }

        private static async Task TrySendClosingAsync(Stream stream, VoiceCloseReason reason)
        {
            try
            {
                using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1)))
                {
                    await SendClosingAsync(stream, reason, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Warning("Chat closing frame not sent", ex, (RelayLogFields.ConnectionId, 0L), (RelayLogFields.UserId, string.Empty), (RelayLogFields.DeviceId, string.Empty));
            }
        }

        private sealed class ChatConnection
        {
            private readonly long _id;
            private readonly string _deviceId;
            private readonly System.Threading.Lock _enqueueGate = new System.Threading.Lock();
            private readonly RelayLifetime _lifetime;
            private readonly BoundedFrameQueue _queue = new BoundedFrameQueue(ConnectionQueueCapacity);
            private readonly TokenBucket _sends;
            private readonly ChatRelayServer _server;
            private readonly SslStream _ssl;
            private readonly string _userId;
            private int _closed;

            internal ChatConnection(long id, string userId, string deviceId, SslStream ssl, ChatRelayServer server)
            {
                _id = id;
                _userId = userId;
                _deviceId = deviceId;
                _ssl = ssl;
                _server = server;
                _lifetime = new RelayLifetime(server._lifetime.Token);
                _sends = new TokenBucket(server._options.SendsPerSecond, server._options.SendBurst, server._nowTicks());
            }

            internal string DeviceId
            {
                get { return _deviceId; }
            }

            internal long Id
            {
                get { return _id; }
            }

            internal bool IsClosed
            {
                get { return Volatile.Read(ref _closed) != 0; }
            }

            internal string UserId
            {
                get { return _userId; }
            }

            /// <summary>Closes the connection once; true only for the call that closed it.</summary>
            internal bool Close(VoiceCloseReason reason)
            {
                if (Interlocked.Exchange(ref _closed, 1) != 0)
                {
                    return false;
                }

                try
                {
                    lock (_enqueueGate)
                    {
                        _queue.Enqueue(BuildFrame(ChatFrameType.Closing, new byte[] { (byte)reason }));
                        _queue.Complete();
                    }
                }
                finally
                {
                    _lifetime.Dispose();
                }

                return true;
            }

            internal CancellationTokenSource CreateReadToken(TimeSpan idleTimeout)
            {
                CancellationTokenSource idle = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
                idle.CancelAfter(idleTimeout);
                return idle;
            }

            internal void Enqueue(byte[] frame)
            {
                lock (_enqueueGate)
                {
                    if (IsClosed)
                    {
                        return;
                    }

                    int dropped = _queue.Enqueue(frame);
                    if (dropped > 0)
                    {
                        LogMessage.Warning("Chat outbound frame dropped: slow reader", (RelayLogFields.ConnectionId, _id), (RelayLogFields.UserId, _userId), (RelayLogFields.DeviceId, _deviceId));
                    }
                }
            }

            internal void EnqueueBacklog(IReadOnlyList<ChatQueuedMessage> messages)
            {
                lock (_enqueueGate)
                {
                    if (IsClosed)
                    {
                        return;
                    }

                    for (int index = 0; index < messages.Count; index++)
                    {
                        _queue.Enqueue(BuildFrame(ChatFrameType.Deliver, ChatCodec.WriteDeliver(messages[index])));
                    }
                }
            }

            internal void StartWriter()
            {
                _ = WriteLoopAsync();
            }

            internal bool TryTakeSend()
            {
                return _sends.TryTake(1, _server._nowTicks());
            }

            private async Task WriteLoopAsync()
            {
                try
                {
                    while (true)
                    {
                        byte[]? frame;
                        if (_queue.TryDequeue(out frame))
                        {
                            using (CancellationTokenSource timeout = new CancellationTokenSource(_server._options.WriteTimeout))
                            {
                                await _ssl.WriteAsync(frame, timeout.Token).ConfigureAwait(false);
                            }

                            continue;
                        }

                        if (_queue.IsCompleted)
                        {
                            return;
                        }

                        await _queue.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException ex)
                {
                    LogMessage.Warning("Chat write timed out or connection closed", ex, (RelayLogFields.ConnectionId, _id), (RelayLogFields.UserId, _userId), (RelayLogFields.DeviceId, _deviceId));
                }
                catch (IOException ex)
                {
                    LogMessage.Warning("Chat write failed", ex, (RelayLogFields.ConnectionId, _id), (RelayLogFields.UserId, _userId), (RelayLogFields.DeviceId, _deviceId));
                }
                catch (ObjectDisposedException ex)
                {
                    LogMessage.Warning("Chat write stream disposed", ex, (RelayLogFields.ConnectionId, _id), (RelayLogFields.UserId, _userId), (RelayLogFields.DeviceId, _deviceId));
                }
                finally
                {
                    if (Interlocked.Exchange(ref _closed, 1) == 0)
                    {
                        _lifetime.Dispose();
                    }
                    _queue.Complete();
                    await _ssl.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
    }
}
