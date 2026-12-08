// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// One authenticated chat device: a read loop (identity key publish, ping, limits), a write loop over a bounded queue
    /// (a slow reader never blocks the relay), and the identity key pinned by the first publish of this device id.
    /// Only ids, a 32 byte identity key and counters are kept; no token and no message bytes.
    /// </summary>
    internal sealed class ChatRelayConnection
    {
        private const int CoalesceBufferSize = 16384;
        private const int IdentityKeyBytes = 32;
        private const int MaxFrameBytes = VoiceProtocol.HeaderSize + VoiceProtocol.MaxTokenBytes;

        private readonly ChatRelayServer _server;
        private readonly Stream _stream;
        private readonly ChatRelayOptions _options;
        private readonly ChatMetrics _metrics;
        private readonly BoundedFrameQueue _queue;
        private readonly CancellationTokenSource _closeCts = new CancellationTokenSource();
        private int _closeReason;

        internal ChatRelayConnection(ChatRelayServer server, long connectionId, VoiceToken token, Stream stream, ChatRelayOptions options, ChatMetrics metrics)
        {
            ConnectionId = connectionId;
            AccountSubject = token.UserId;
            DeviceId = token.RoomId;
            _server = server;
            _stream = stream;
            _options = options;
            _metrics = metrics;
            _queue = new BoundedFrameQueue(options.ListenerQueueCapacity);
        }

        /// <summary>Server-assigned connection id (logged instead of anything about the person).</summary>
        internal long ConnectionId { get; }

        /// <summary>The account subject from the validated token.</summary>
        internal string AccountSubject { get; }

        /// <summary>The device id from the validated token.</summary>
        internal string DeviceId { get; }

        /// <summary>The first close reason, or None while open.</summary>
        internal VoiceCloseReason CloseReason
        {
            get { return (VoiceCloseReason)Volatile.Read(ref _closeReason); }
        }

        /// <summary>
        /// Closes the connection with a reason. Returns true only for the call that actually started the close, so callers
        /// can count a live device out exactly once; later calls do nothing. Safe from any thread.
        /// </summary>
        internal bool Close(VoiceCloseReason reason)
        {
            if (Interlocked.CompareExchange(ref _closeReason, (int)reason, 0) != 0)
            {
                return false;
            }
            _queue.Complete();
            _closeCts.Cancel();
            return true;
        }

        /// <summary>Queues one result frame carrying a status byte.</summary>
        internal void EnqueueStatus(ChatFrameType type, ChatStatus status)
        {
            byte[] payload = new byte[1];
            payload[0] = (byte)status;
            EnqueueFrame(type, payload);
        }

        /// <summary>Runs both loops until the connection closes, then reports the close so the server can forget the device.</summary>
        internal async Task RunAsync(Action<ChatRelayConnection> onClosed)
        {
            Task writer = WriteLoopAsync();
            try
            {
                await ReadLoopAsync().ConfigureAwait(false);
            }
            finally
            {
                // Every exit path, including an unexpected read fault: close, let the writer flush its Closing frame and
                // dispose the stream, then let the server drop this connection if it is still the device's current one.
                Close(VoiceCloseReason.RemoteClosed);
                try
                {
                    await writer.ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    LogMessage.Error("Chat relay write loop faulted", ex, ("connectionId", ConnectionId), ("accountSubject", AccountSubject), ("deviceId", DeviceId));
                }
                finally
                {
                    _stream.Dispose();
                    onClosed(this);
                }
            }
            LogMessage.Info("Chat relay connection closed", ("connectionId", ConnectionId), ("accountSubject", AccountSubject), ("deviceId", DeviceId), ("reason", CloseReason.ToString()));
        }

        private async Task ReadLoopAsync()
        {
            byte[] header = new byte[VoiceProtocol.HeaderSize];
            byte[] payload = new byte[VoiceProtocol.MaxTokenBytes];
            using (CancellationTokenSource idle = CancellationTokenSource.CreateLinkedTokenSource(_closeCts.Token))
            {
                try
                {
                    while (true)
                    {
                        idle.CancelAfter(_options.IdleTimeout);
                        if (!await VoiceProtocol.ReadExactAsync(_stream, header, 0, VoiceProtocol.HeaderSize, idle.Token).ConfigureAwait(false))
                        {
                            return;
                        }
                        ChatFrameType type = (ChatFrameType)header[0];
                        int length = (header[1] << 8) | header[2];
                        if (!IsValidClientLength(type, length))
                        {
                            Close(VoiceCloseReason.ProtocolViolation);
                            return;
                        }
                        if (!await VoiceProtocol.ReadExactAsync(_stream, payload, 0, length, idle.Token).ConfigureAwait(false))
                        {
                            return;
                        }
                        if (type == ChatFrameType.Ping)
                        {
                            EnqueueFrame(ChatFrameType.Pong, payload.AsSpan(0, length));
                            continue;
                        }
                        ChatStatus status = _server.PublishIdentityKey(DeviceId, payload.AsSpan(0, IdentityKeyBytes));
                        byte[] result = new byte[3];
                        result[0] = (byte)status;
                        EnqueueFrame(ChatFrameType.BundleResult, result);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected: Close() cancels _closeCts to unblock this read (replace, disconnect, server stop, write
                    // failure), and the idle timer cancels it when the client sends nothing. Not a fault.
                    if (!_closeCts.IsCancellationRequested)
                    {
                        Close(VoiceCloseReason.IdleTimeout);
                    }
                    LogMessage.Warning("Chat relay read loop ended by close or idle timeout", ("connectionId", ConnectionId), ("accountSubject", AccountSubject), ("deviceId", DeviceId), ("reason", CloseReason.ToString()));
                }
                catch (IOException ex)
                {
                    LogMessage.Warning("Chat relay read failed", ex, ("connectionId", ConnectionId), ("accountSubject", AccountSubject), ("deviceId", DeviceId));
                }
                catch (ObjectDisposedException ex)
                {
                    LogMessage.Warning("Chat relay read on a disposed stream", ex, ("connectionId", ConnectionId), ("accountSubject", AccountSubject), ("deviceId", DeviceId));
                }
            }
        }

        private static bool IsValidClientLength(ChatFrameType type, int length)
        {
            if (type == ChatFrameType.Ping)
            {
                return length <= VoiceProtocol.MaxPingBytes;
            }
            if (type == ChatFrameType.PublishBundle)
            {
                return length == IdentityKeyBytes;
            }
            return false;
        }

        private void EnqueueFrame(ChatFrameType type, ReadOnlySpan<byte> payload)
        {
            byte[] frame = new byte[VoiceProtocol.HeaderSize + payload.Length];
            frame[0] = (byte)type;
            BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(1, 2), (ushort)payload.Length);
            payload.CopyTo(frame.AsSpan(VoiceProtocol.HeaderSize));
            _queue.Enqueue(frame);
        }

        private async Task WriteLoopAsync()
        {
            byte[] buffer = new byte[CoalesceBufferSize];
            using (CancellationTokenSource writeCts = new CancellationTokenSource())
            {
                try
                {
                    while (true)
                    {
                        int used = 0;
                        byte[]? frame;
                        while (used < CoalesceBufferSize - MaxFrameBytes && _queue.TryDequeue(out frame))
                        {
                            Buffer.BlockCopy(frame, 0, buffer, used, frame.Length);
                            used += frame.Length;
                        }
                        if (used > 0)
                        {
                            writeCts.CancelAfter(_options.WriteTimeout);
                            await _stream.WriteAsync(buffer.AsMemory(0, used), writeCts.Token).ConfigureAwait(false);
                            writeCts.CancelAfter(Timeout.InfiniteTimeSpan);
                            // Counted after the awaited write returns, at the one place every queued frame leaves, so a
                            // timed-out or failed write is not counted as sent.
                            _metrics.CountBytesOut(used);
                            continue;
                        }
                        if (_queue.IsCompleted)
                        {
                            break;
                        }
                        await _queue.WaitAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                    byte[] closing = new byte[VoiceProtocol.HeaderSize + 1];
                    closing[0] = (byte)ChatFrameType.Closing;
                    BinaryPrimitives.WriteUInt16BigEndian(closing.AsSpan(1, 2), 1);
                    closing[VoiceProtocol.HeaderSize] = (byte)CloseReason;
                    writeCts.CancelAfter(_options.WriteTimeout);
                    await _stream.WriteAsync(closing.AsMemory(0, closing.Length), writeCts.Token).ConfigureAwait(false);
                    _metrics.CountBytesOut(closing.Length);
                }
                catch (OperationCanceledException ex)
                {
                    Close(VoiceCloseReason.WriteTimeout);
                    LogMessage.Warning("Chat relay write timed out", ex, ("connectionId", ConnectionId));
                }
                catch (IOException ex)
                {
                    Close(VoiceCloseReason.RemoteClosed);
                    LogMessage.Warning("Chat relay write failed", ex, ("connectionId", ConnectionId));
                }
                catch (ObjectDisposedException ex)
                {
                    Close(VoiceCloseReason.RemoteClosed);
                    LogMessage.Warning("Chat relay write on a disposed stream", ex, ("connectionId", ConnectionId));
                }
                finally
                {
                    _closeCts.Cancel();
                    _stream.Dispose();
                }
            }
        }
    }
}
