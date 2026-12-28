// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Client for <see cref="ChatRelayServer"/> over TLS. It carries sealed envelopes only: it never decrypts and never logs
    /// message bytes, keys or tokens. Every call has a timeout and honors cancellation. A lost connection ends every waiting
    /// call with <see cref="ChatClientException"/> and raises <see cref="Disconnected"/> once. There is no automatic
    /// reconnect: create a new client to connect again.
    /// </summary>
    public sealed class ChatClient : IAsyncDisposable
    {
        private const string FrameTypeField = "frameType";

        private const int PingLength = 8;

        private const string PortField = "port";

        private readonly int _port;
        private readonly TimeSpan _requestTimeout;
        private readonly Queue<TaskCompletionSource<byte[]>> _bundleResults = new Queue<TaskCompletionSource<byte[]>>();
        private readonly RemoteCertificateValidationCallback? _certificateValidation;
        private readonly object _gate = new object();
        private readonly string _host;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly Dictionary<string, TaskCompletionSource<bool>> _pendingPings = new Dictionary<string, TaskCompletionSource<bool>>(StringComparer.Ordinal);
        private readonly Dictionary<string, TaskCompletionSource<ChatStatus>> _pendingReports = new Dictionary<string, TaskCompletionSource<ChatStatus>>(StringComparer.Ordinal);
        private readonly Dictionary<string, TaskCompletionSource<ChatStatus>> _pendingSends = new Dictionary<string, TaskCompletionSource<ChatStatus>>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _writeGate = new SemaphoreSlim(1, 1);

        private bool _closed;
        private VoiceCloseReason _closeReason;
        private bool _connectStarted;
        private Task? _readLoop;
        private SslStream? _ssl;
        private TcpClient? _tcp;

        /// <summary>Creates a client; subscribe to the events, then call <see cref="ConnectAsync"/>.</summary>
        /// <param name="host">The relay host name, also the TLS target host.</param>
        /// <param name="port">The relay port.</param>
        /// <param name="certificateValidation">
        /// The certificate check, for pinning or tests. Null means the system trust store. The check is never skipped.
        /// </param>
        /// <param name="requestTimeout">The timeout of each call, including connect.</param>
        /// <exception cref="ArgumentException"><paramref name="host"/> is blank.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="port"/> or <paramref name="requestTimeout"/> is out of range.</exception>
        public ChatClient(string host, int port, RemoteCertificateValidationCallback? certificateValidation, TimeSpan requestTimeout)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(host);
            if (port < 1 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(port), "The port must be from 1 to 65535.");
            }

            if (requestTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(requestTimeout), "The request timeout must be positive.");
            }

            _host = host;
            _port = port;
            _certificateValidation = certificateValidation;
            _requestTimeout = requestTimeout;
        }

        /// <summary>Raised once when the connection is lost or the relay closes it. Not raised by <see cref="DisposeAsync"/>.</summary>
        public event EventHandler<ChatDisconnectedEventArgs>? Disconnected;

        /// <summary>Raised on the read loop for each delivered sealed message; keep handlers short.</summary>
        public event EventHandler<ChatDeliveredEventArgs>? MessageDelivered;

        /// <summary>Acknowledges a delivered message so the relay drops it. The relay sends no answer.</summary>
        /// <param name="messageId">The 16-byte message id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that completes when the frame is written.</returns>
        /// <exception cref="ArgumentException"><paramref name="messageId"/> is not 16 bytes.</exception>
        /// <exception cref="ChatClientException">The connection is closed or was lost.</exception>
        /// <exception cref="TimeoutException">The write did not finish within the request timeout.</exception>
        public async Task AckAsync(ReadOnlyMemory<byte> messageId, CancellationToken cancellationToken)
        {
            RequireLength(messageId, ChatCodec.MessageIdLength, nameof(messageId));
            using CancellationTokenSource timeout = CreateTimeout(cancellationToken);
            try
            {
                await WriteFrameAsync(ChatFrameType.Ack, messageId.ToArray(), null, timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                LogMessage.Warning("Chat client ack timed out", ex, (PortField, _port));
                throw new TimeoutException("The chat relay ack was not written within the request timeout.", ex);
            }
        }

        /// <summary>Connects over TLS, sends Hello with the token and waits for HelloOk. Call once.</summary>
        /// <param name="token">The relay token (never logged).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that completes when the relay accepted the token.</returns>
        /// <exception cref="ArgumentException"><paramref name="token"/> is blank or too long.</exception>
        /// <exception cref="InvalidOperationException">Connect was already called.</exception>
        /// <exception cref="ChatClientException">The relay refused the token (<see cref="VoiceCloseReason.AuthFailed"/>) or broke the protocol.</exception>
        /// <exception cref="AuthenticationException">The relay certificate was refused.</exception>
        /// <exception cref="TimeoutException">Connect did not finish within the request timeout.</exception>
        public async Task ConnectAsync(string token, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(token);
            byte[] tokenBytes = Encoding.ASCII.GetBytes(token);
            if (tokenBytes.Length > VoiceProtocol.MaxTokenBytes)
            {
                throw new ArgumentException("The token is too long.", nameof(token));
            }

            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_lifetime.IsCancellationRequested, this);
                if (_connectStarted)
                {
                    throw new InvalidOperationException("ConnectAsync was already called on this client.");
                }

                _connectStarted = true;
            }

            TcpClient tcp = new TcpClient();
            SslStream? ssl = null;
            using CancellationTokenSource timeout = CreateTimeout(cancellationToken);
            try
            {
                tcp.NoDelay = true;
                await tcp.ConnectAsync(_host, _port, timeout.Token).ConfigureAwait(false);
                ssl = new SslStream(tcp.GetStream(), false);
                SslClientAuthenticationOptions tls = new SslClientAuthenticationOptions();
                tls.TargetHost = _host;
                tls.EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
                tls.RemoteCertificateValidationCallback = _certificateValidation;
                await ssl.AuthenticateAsClientAsync(tls, timeout.Token).ConfigureAwait(false);
                await HandshakeAsync(ssl, tokenBytes, timeout.Token).ConfigureAwait(false);
                lock (_gate)
                {
                    // DisposeAsync may have run during the handshake: never hand a live transport to a disposed client.
                    ObjectDisposedException.ThrowIf(_lifetime.IsCancellationRequested, this);
                    _tcp = tcp;
                    _ssl = ssl;
                    _readLoop = Task.Run(() => RunReadLoopAsync(ssl), CancellationToken.None);
                }
            }
            catch (OperationCanceledException ex) when (_lifetime.IsCancellationRequested)
            {
                LogMessage.Warning("Chat client disposed during connect; connection disposed", ex, (PortField, _port));
                await DisposeTransportAsync(ssl, tcp).ConfigureAwait(false);
                throw new ObjectDisposedException(nameof(ChatClient), ex);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                LogMessage.Warning("Chat client connect timed out; connection disposed", ex, (PortField, _port));
                await DisposeTransportAsync(ssl, tcp).ConfigureAwait(false);
                throw new TimeoutException("The chat relay connect did not finish within the request timeout.", ex);
            }
            catch (Exception ex)
            {
                LogMessage.Warning("Chat client connect failed; connection disposed", ex, (PortField, _port));
                await DisposeTransportAsync(ssl, tcp).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>Closes the connection. Waiting calls end with <see cref="ObjectDisposedException"/>; no event is raised.</summary>
        /// <returns>A task that completes when the read loop has stopped.</returns>
        public async ValueTask DisposeAsync()
        {
            SslStream? ssl;
            TcpClient? tcp;
            Task? readLoop;
            lock (_gate)
            {
                if (_lifetime.IsCancellationRequested)
                {
                    return;
                }

                _lifetime.Cancel();
                ssl = _ssl;
                tcp = _tcp;
                readLoop = _readLoop;
            }

            Fail(VoiceCloseReason.None, new ObjectDisposedException(nameof(ChatClient)), false);
            await DisposeTransportAsync(ssl, tcp).ConfigureAwait(false);
            if (readLoop != null)
            {
                await readLoop.ConfigureAwait(false);
            }

            _lifetime.Dispose();
        }

        /// <summary>Claims one bundle per device of a user (each one-time prekey is handed out once).</summary>
        /// <param name="userId">The user whose devices to fetch.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The relay's status and the claimed bundles.</returns>
        /// <exception cref="ArgumentException"><paramref name="userId"/> is not a valid id.</exception>
        /// <exception cref="ChatClientException">The connection is closed, was lost, or the answer was malformed.</exception>
        /// <exception cref="TimeoutException">No answer within the request timeout.</exception>
        public async Task<ChatFetchResult> FetchBundleAsync(string userId, CancellationToken cancellationToken)
        {
            RequireId(userId, nameof(userId));
            List<byte> payload = new List<byte>(1 + userId.Length);
            ChatCodec.WriteString(payload, userId);
            byte[] answer = await RequestBundleAsync(ChatFrameType.FetchBundle, payload.ToArray(), cancellationToken).ConfigureAwait(false);
            if (!ChatCodec.TryReadBundleResult(answer, out ChatStatus status, out IReadOnlyList<ChatDeviceBundle> devices))
            {
                throw new ChatClientException(VoiceCloseReason.ProtocolViolation, "The chat relay sent a malformed BundleResult.", null);
            }

            return new ChatFetchResult(status, devices);
        }

        /// <summary>Sends a ping and waits for the matching pong.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that completes when the pong arrives.</returns>
        /// <exception cref="ChatClientException">The connection is closed or was lost.</exception>
        /// <exception cref="TimeoutException">No pong within the request timeout.</exception>
        public async Task PingAsync(CancellationToken cancellationToken)
        {
            byte[] nonce = RandomNumberGenerator.GetBytes(PingLength);
            string key = Convert.ToHexString(nonce);
            TaskCompletionSource<bool> pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            await RequestAsync(ChatFrameType.Ping, nonce, pending, () => Register(_pendingPings, key, pending), () => Unregister(_pendingPings, key), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Publishes this device's public bundle.</summary>
        /// <param name="bundle">The public bundle (public keys only).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The relay's status, for example Ok, BadSignature or IdentityMismatch.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bundle"/> is null.</exception>
        /// <exception cref="ChatClientException">The connection is closed, was lost, or the answer was malformed.</exception>
        /// <exception cref="TimeoutException">No answer within the request timeout.</exception>
        public async Task<ChatStatus> PublishBundleAsync(ChatBundle bundle, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(bundle);
            byte[] answer = await RequestBundleAsync(ChatFrameType.PublishBundle, ChatCodec.WriteBundle(bundle), cancellationToken).ConfigureAwait(false);
            if (!ChatCodec.TryReadBundleResult(answer, out ChatStatus status, out _))
            {
                throw new ChatClientException(VoiceCloseReason.ProtocolViolation, "The chat relay sent a malformed BundleResult.", null);
            }

            return status;
        }

        /// <summary>Reports a delivered message by disclosing it with its franking key.</summary>
        /// <param name="delivered">The message as delivered.</param>
        /// <param name="frankingKey">The 32-byte franking key from the opened content.</param>
        /// <param name="message">The disclosed message bytes (never logged).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The relay's status, for example Ok, InvalidReport or RateLimited.</returns>
        /// <exception cref="ArgumentException">An argument has the wrong size.</exception>
        /// <exception cref="InvalidOperationException">A report of the same message is already waiting.</exception>
        /// <exception cref="ChatClientException">The connection is closed or was lost.</exception>
        /// <exception cref="TimeoutException">No answer within the request timeout.</exception>
        public async Task<ChatStatus> ReportAsync(ChatQueuedMessage delivered, ReadOnlyMemory<byte> frankingKey, ReadOnlyMemory<byte> message, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(delivered);
            RequireLength(frankingKey, ChatCodec.CommitmentLength, nameof(frankingKey));
            RequireLength(delivered.MessageId, ChatCodec.MessageIdLength, nameof(delivered));
            ChatMessageOrigin origin = new ChatMessageOrigin(delivered.SenderUserId, delivered.SenderDeviceId, delivered.MessageId.ToArray(), delivered.ServerTimeMs);
            byte[] payload = ChatCodec.WriteReport(origin, delivered.Commitment.Span, delivered.Stamp.Span, frankingKey.Span, message.Span);
            RequirePayload(payload, nameof(message));
            string key = Convert.ToHexString(delivered.MessageId.Span);
            TaskCompletionSource<ChatStatus> pending = new TaskCompletionSource<ChatStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
            return await RequestAsync(ChatFrameType.Report, payload, pending, () => Register(_pendingReports, key, pending), () => Unregister(_pendingReports, key), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Sends one sealed envelope to recipient devices.</summary>
        /// <param name="messageId">The 16-byte message id, unique per sender.</param>
        /// <param name="commitment">The 32-byte franking commitment.</param>
        /// <param name="recipientDeviceIds">The recipient device ids (1 to 255).</param>
        /// <param name="envelope">The sealed envelope (never decrypted, never logged).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The relay's status, for example Ok, UnknownRecipient or QueueFull.</returns>
        /// <exception cref="ArgumentException">An argument has the wrong size or an id is invalid.</exception>
        /// <exception cref="InvalidOperationException">A send with the same message id is already waiting.</exception>
        /// <exception cref="ChatClientException">The connection is closed or was lost.</exception>
        /// <exception cref="TimeoutException">No answer within the request timeout.</exception>
        public async Task<ChatStatus> SendAsync(ReadOnlyMemory<byte> messageId, ReadOnlyMemory<byte> commitment, IReadOnlyList<string> recipientDeviceIds, ReadOnlyMemory<byte> envelope, CancellationToken cancellationToken)
        {
            RequireLength(messageId, ChatCodec.MessageIdLength, nameof(messageId));
            RequireLength(commitment, ChatCodec.CommitmentLength, nameof(commitment));
            ArgumentNullException.ThrowIfNull(recipientDeviceIds);
            if (recipientDeviceIds.Count < 1 || recipientDeviceIds.Count > byte.MaxValue)
            {
                throw new ArgumentException("Expected 1 to 255 recipient device ids.", nameof(recipientDeviceIds));
            }

            for (int index = 0; index < recipientDeviceIds.Count; index++)
            {
                RequireId(recipientDeviceIds[index], nameof(recipientDeviceIds));
            }

            byte[] payload = ChatCodec.WriteSend(messageId.Span, commitment.Span, recipientDeviceIds, envelope.Span);
            RequirePayload(payload, nameof(envelope));
            string key = Convert.ToHexString(messageId.Span);
            TaskCompletionSource<ChatStatus> pending = new TaskCompletionSource<ChatStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
            return await RequestAsync(ChatFrameType.Send, payload, pending, () => Register(_pendingSends, key, pending), () => Unregister(_pendingSends, key), cancellationToken).ConfigureAwait(false);
        }

        private static byte[] BuildFrame(ChatFrameType type, byte[] payload)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + payload.Length];
            VoiceProtocol.WriteHeader(frame, (VoiceFrameType)(byte)type, payload.Length);
            payload.CopyTo(frame, VoiceProtocol.HeaderSize);
            return frame;
        }

        private static string CloseMessage(VoiceCloseReason reason)
        {
            return reason == VoiceCloseReason.None
                ? "The chat relay connection was lost."
                : "The chat relay closed the connection: " + reason.ToString() + ".";
        }

        private static void Complete<T>(Dictionary<string, TaskCompletionSource<T>> pending, object gate, string key, T value)
        {
            TaskCompletionSource<T>? source;
            lock (gate)
            {
                if (!pending.Remove(key, out source))
                {
                    return;
                }
            }

            source.TrySetResult(value);
        }

        private CancellationTokenSource CreateTimeout(CancellationToken cancellationToken)
        {
            CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
            timeout.CancelAfter(_requestTimeout);
            return timeout;
        }

        private static void DisposeTransport(SslStream? ssl, TcpClient? tcp)
        {
            if (ssl != null)
            {
                ssl.Dispose();
            }

            if (tcp != null)
            {
                tcp.Dispose();
            }
        }

        private static async Task DisposeTransportAsync(SslStream? ssl, TcpClient? tcp)
        {
            if (ssl != null)
            {
                await ssl.DisposeAsync().ConfigureAwait(false);
            }

            if (tcp != null)
            {
                tcp.Dispose();
            }
        }

        private void Fail(VoiceCloseReason reason, Exception? cause, bool raiseEvent)
        {
            List<TaskCompletionSource<byte[]>> bundles;
            List<TaskCompletionSource<bool>> pings;
            List<TaskCompletionSource<ChatStatus>> statuses;
            SslStream? ssl;
            TcpClient? tcp;
            lock (_gate)
            {
                if (_closed)
                {
                    return;
                }

                _closed = true;
                _closeReason = reason;
                bundles = new List<TaskCompletionSource<byte[]>>(_bundleResults);
                _bundleResults.Clear();
                pings = new List<TaskCompletionSource<bool>>(_pendingPings.Values);
                _pendingPings.Clear();
                statuses = new List<TaskCompletionSource<ChatStatus>>(_pendingSends.Values);
                statuses.AddRange(_pendingReports.Values);
                _pendingSends.Clear();
                _pendingReports.Clear();
                ssl = _ssl;
                tcp = _tcp;
            }

            Exception error = cause != null && cause.GetType() == typeof(ObjectDisposedException)
                ? cause
                : new ChatClientException(reason, CloseMessage(reason), cause);
            FailAll(bundles, error);
            FailAll(pings, error);
            FailAll(statuses, error);
            if (!raiseEvent)
            {
                return;
            }

            DisposeTransport(ssl, tcp);
            RaiseDisconnected(reason);
        }

        private static void FailAll<T>(List<TaskCompletionSource<T>> sources, Exception error)
        {
            foreach (TaskCompletionSource<T> source in sources)
            {
                source.TrySetException(error);
            }
        }

        private bool HandleBundleResult(byte[] payload)
        {
            TaskCompletionSource<byte[]>? bundle = null;
            lock (_gate)
            {
                if (_bundleResults.Count > 0)
                {
                    bundle = _bundleResults.Dequeue();
                }
            }

            if (bundle == null)
            {
                return false;
            }

            bundle.TrySetResult(payload);
            return true;
        }

        private bool HandleDeliver(byte[] payload)
        {
            if (!ChatCodec.TryReadDeliver(payload, out ChatQueuedMessage? message) || message == null)
            {
                return false;
            }

            RaiseDelivered(message);
            return true;
        }

        private bool HandleFrame(ChatFrameType type, byte[] payload)
        {
            switch (type)
            {
                case ChatFrameType.Deliver:
                    return HandleDeliver(payload);
                case ChatFrameType.BundleResult:
                    return HandleBundleResult(payload);
                case ChatFrameType.SendResult:
                    return HandleMessageResult(_pendingSends, payload);
                case ChatFrameType.ReportResult:
                    return HandleMessageResult(_pendingReports, payload);
                case ChatFrameType.Pong:
                    return HandlePong(payload);
                default:
                    return false;
            }
        }

        private bool HandleMessageResult(Dictionary<string, TaskCompletionSource<ChatStatus>> pending, byte[] payload)
        {
            if (payload.Length != ChatCodec.MessageIdLength + 1)
            {
                return false;
            }

            string key = Convert.ToHexString(payload.AsSpan(0, ChatCodec.MessageIdLength));
            Complete(pending, _gate, key, (ChatStatus)payload[ChatCodec.MessageIdLength]);
            return true;
        }

        private bool HandlePong(byte[] payload)
        {
            if (payload.Length != PingLength)
            {
                return false;
            }

            Complete(_pendingPings, _gate, Convert.ToHexString(payload), true);
            return true;
        }

        private static async Task HandshakeAsync(SslStream ssl, byte[] tokenBytes, CancellationToken cancellationToken)
        {
            await ssl.WriteAsync(BuildFrame(ChatFrameType.Hello, tokenBytes), cancellationToken).ConfigureAwait(false);
            (bool ok, ChatFrameType type, byte[] payload) = await ReadFrameAsync(ssl, cancellationToken).ConfigureAwait(false);
            if (!ok)
            {
                throw new ChatClientException(VoiceCloseReason.None, "The chat relay closed the connection before HelloOk.", null);
            }

            if (type == ChatFrameType.Closing)
            {
                VoiceCloseReason reason = payload.Length == 1 ? (VoiceCloseReason)payload[0] : VoiceCloseReason.ProtocolViolation;
                throw new ChatClientException(reason, "The chat relay refused the connection: " + reason.ToString() + ".", null);
            }

            if (type != ChatFrameType.HelloOk || payload.Length != 1 || payload[0] != (byte)ChatStatus.Ok)
            {
                throw new ChatClientException(VoiceCloseReason.ProtocolViolation, "The chat relay did not answer Hello with HelloOk.", null);
            }
        }

        private void RaiseDelivered(ChatQueuedMessage message)
        {
            EventHandler<ChatDeliveredEventArgs>? handler = MessageDelivered;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(this, new ChatDeliveredEventArgs(message));
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Chat client MessageDelivered handler threw", ex, (PortField, _port));
            }
        }

        private void RaiseDisconnected(VoiceCloseReason reason)
        {
            EventHandler<ChatDisconnectedEventArgs>? handler = Disconnected;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(this, new ChatDisconnectedEventArgs(reason));
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Chat client Disconnected handler threw", ex, (PortField, _port));
            }
        }

        private static async Task<(bool Ok, ChatFrameType Type, byte[] Payload)> ReadFrameAsync(SslStream ssl, CancellationToken cancellationToken)
        {
            byte[] header = new byte[VoiceProtocol.HeaderSize];
            if (!await VoiceProtocol.ReadExactAsync(ssl, header, 0, VoiceProtocol.HeaderSize, cancellationToken).ConfigureAwait(false))
            {
                return (false, ChatFrameType.Unknown, Array.Empty<byte>());
            }

            int length = (header[1] << 8) | header[2];
            byte[] payload = new byte[length];
            if (length > 0 && !await VoiceProtocol.ReadExactAsync(ssl, payload, 0, length, cancellationToken).ConfigureAwait(false))
            {
                return (false, ChatFrameType.Unknown, Array.Empty<byte>());
            }

            return (true, (ChatFrameType)header[0], payload);
        }

        private static void Register<T>(Dictionary<string, TaskCompletionSource<T>> pending, string key, TaskCompletionSource<T> source)
        {
            if (!pending.TryAdd(key, source))
            {
                throw new InvalidOperationException("A request with the same message id is already waiting.");
            }
        }

        private async Task<T> RequestAsync<T>(ChatFrameType type, byte[] payload, TaskCompletionSource<T> pending, Action register, Action unregister, CancellationToken cancellationToken)
        {
            using CancellationTokenSource timeout = CreateTimeout(cancellationToken);
            try
            {
                await WriteFrameAsync(type, payload, register, timeout.Token).ConfigureAwait(false);
                return await pending.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                lock (_gate)
                {
                    unregister();
                }

                ObjectDisposedException.ThrowIf(_lifetime.IsCancellationRequested, this);
                if (cancellationToken.IsCancellationRequested)
                {
                    LogMessage.Warning("Chat client request cancelled", ex, (PortField, _port), (FrameTypeField, (int)type));
                    throw;
                }

                LogMessage.Warning("Chat client request timed out", ex, (PortField, _port), (FrameTypeField, (int)type));
                throw new TimeoutException("The chat relay did not answer " + type.ToString() + " within the request timeout.", ex);
            }
        }

        private Task<byte[]> RequestBundleAsync(ChatFrameType type, byte[] payload, CancellationToken cancellationToken)
        {
            TaskCompletionSource<byte[]> pending = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);

            // The relay answers bundle requests in order on one connection. A caller that gives up leaves its entry in
            // the queue so the late answer is matched to it and dropped, keeping later answers aligned.
            return RequestAsync(type, payload, pending, () => _bundleResults.Enqueue(pending), () => pending.TrySetCanceled(cancellationToken), cancellationToken);
        }

        private static void RequireId(string id, string name)
        {
            if (!VoiceProtocol.IsValidId(id))
            {
                throw new ArgumentException("Expected a valid id.", name);
            }
        }

        private static void RequireLength(ReadOnlyMemory<byte> value, int length, string name)
        {
            if (value.Length != length)
            {
                throw new ArgumentException("Expected " + length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes.", name);
            }
        }

        private static void RequirePayload(byte[] payload, string name)
        {
            if (payload.Length > VoiceProtocol.MaxPayload)
            {
                throw new ArgumentException("The frame would exceed the relay's maximum payload.", name);
            }
        }

        private async Task RunReadLoopAsync(SslStream ssl)
        {
            VoiceCloseReason reason = VoiceCloseReason.None;
            Exception? cause = null;
            try
            {
                while (true)
                {
                    (bool ok, ChatFrameType type, byte[] payload) = await ReadFrameAsync(ssl, _lifetime.Token).ConfigureAwait(false);
                    if (!ok)
                    {
                        break;
                    }

                    if (type == ChatFrameType.Closing)
                    {
                        reason = payload.Length == 1 ? (VoiceCloseReason)payload[0] : VoiceCloseReason.ProtocolViolation;
                        break;
                    }

                    if (!HandleFrame(type, payload))
                    {
                        LogMessage.Warning("Chat client received an unexpected or malformed frame", (PortField, _port), (FrameTypeField, (int)type));
                        reason = VoiceCloseReason.ProtocolViolation;
                        break;
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Chat client read loop stopped", ex, (PortField, _port));
                cause = ex;
            }
            catch (IOException ex)
            {
                LogMessage.Warning("Chat client connection lost", ex, (PortField, _port));
                cause = ex;
            }
            catch (ObjectDisposedException ex)
            {
                LogMessage.Warning("Chat client stream closed", ex, (PortField, _port));
                cause = ex;
            }

            Fail(reason, cause == null || cause.GetType() == typeof(ObjectDisposedException) ? null : cause, !_lifetime.IsCancellationRequested);
        }

        private void ThrowIfUnavailable()
        {
            ObjectDisposedException.ThrowIf(_lifetime.IsCancellationRequested, this);
            if (_ssl == null)
            {
                throw new InvalidOperationException("Call ConnectAsync first.");
            }

            if (_closed)
            {
                throw new ChatClientException(_closeReason, CloseMessage(_closeReason), null);
            }
        }

        private static void Unregister<T>(Dictionary<string, TaskCompletionSource<T>> pending, string key)
        {
            pending.Remove(key);
        }

        private async Task WriteFrameAsync(ChatFrameType type, byte[] payload, Action? register, CancellationToken cancellationToken)
        {
            byte[] frame = BuildFrame(type, payload);
            await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                SslStream ssl;
                lock (_gate)
                {
                    ThrowIfUnavailable();
                    if (register != null)
                    {
                        register();
                    }

                    ssl = _ssl!;
                }

                try
                {
                    await ssl.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
                {
                    // A partial write leaves the stream unusable, so the connection ends for every caller.
                    LogMessage.Warning("Chat client write failed; connection closed", ex, (PortField, _port), (FrameTypeField, (int)type));
                    Fail(VoiceCloseReason.None, ex, !_lifetime.IsCancellationRequested);
                    throw;
                }
            }
            finally
            {
                _writeGate.Release();
            }
        }
    }
}
