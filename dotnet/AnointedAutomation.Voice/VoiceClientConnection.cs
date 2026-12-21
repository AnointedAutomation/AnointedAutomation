// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// One authenticated client on the server: a read loop (audio in, rate and size limits, forward to the room) and a write
    /// loop (drain the bounded queue, coalesce frames into one TLS write). Audio bytes are forwarded and never stored or logged.
    /// </summary>
    internal sealed class VoiceClientConnection : IVoiceConnection
    {
        private const int CoalesceBufferSize = 16384;
        private readonly CancellationTokenSource _closeCts = new CancellationTokenSource();
        private readonly BoundedFrameQueue _mediaQueue;
        private readonly VoiceMetrics _metrics;
        private readonly VoiceServerOptions _options;
        private readonly BoundedFrameQueue _queue;

        private readonly Stream _stream;
        private readonly byte[] _userIdAscii;
        // One pending wakeup is enough: a signal while one is already pending is dropped by TryWrite (it returns false),
        // so signalling never throws.
        private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { SingleReader = true });
        private int _closeReason;

        internal VoiceClientConnection(long connectionId, VoiceToken token, Stream stream, VoiceServerOptions options, VoiceMetrics metrics)
        {
            ConnectionId = connectionId;
            UserId = token.UserId;
            RoomId = token.RoomId;
            _userIdAscii = Encoding.ASCII.GetBytes(token.UserId);
            _stream = stream;
            _options = options;
            _metrics = metrics;
            _queue = new BoundedFrameQueue(options.ListenerQueueCapacity);
            _mediaQueue = new BoundedFrameQueue(options.MaxQueuedMediaFrames);
        }

        public long ConnectionId { get; }

        public string RoomId { get; }

        public string UserId { get; }

        /// <summary>The first close reason, or None while open.</summary>
        internal VoiceCloseReason CloseReason
        {
            get { return (VoiceCloseReason)Volatile.Read(ref _closeReason); }
        }

        public void Close(VoiceCloseReason reason)
        {
            if (Interlocked.CompareExchange(ref _closeReason, (int)reason, 0) != 0)
            {
                return;
            }
            _queue.Complete();
            _mediaQueue.Complete();
            SignalWriter();
            _closeCts.Cancel();
        }

        public int Enqueue(byte[] frame)
        {
            int dropped = _queue.Enqueue(frame);
            SignalWriter();
            return dropped;
        }

        public int EnqueueMedia(byte[] frame)
        {
            int dropped = _mediaQueue.Enqueue(frame);
            SignalWriter();
            return dropped;
        }

        /// <summary>Runs both loops until the connection closes, then leaves the room.</summary>
        internal async Task RunAsync(VoiceRoom room, VoiceRegistry registry)
        {
            Task writer = WriteLoopAsync();
            try
            {
                await ReadLoopAsync(room).ConfigureAwait(false);
            }
            finally
            {
                // Every exit path, including an unexpected read-loop exception: close, let the writer flush and dispose the
                // stream, then leave the room. A writer fault is logged by its own catch and must not skip the room removal.
                Close(VoiceCloseReason.RemoteClosed);
                try
                {
                    await writer.ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    LogMessage.Error("Voice write loop faulted", ex, (RelayLogFields.ConnectionId, ConnectionId), (RelayLogFields.UserId, UserId), (RelayLogFields.RoomId, RoomId));
                }
                finally
                {
                    await _stream.DisposeAsync().ConfigureAwait(false);
                    registry.Remove(this);
                }
            }
            LogMessage.Info("Voice connection closed", (RelayLogFields.ConnectionId, ConnectionId), (RelayLogFields.UserId, UserId), (RelayLogFields.RoomId, RoomId), ("reason", CloseReason.ToString()));
        }

        private async Task ReadLoopAsync(VoiceRoom room)
        {
            byte[] header = new byte[VoiceProtocol.HeaderSize];
            byte[] payload = new byte[VoiceProtocol.MaxMediaPayload];
            TokenBucket frameBucket = new TokenBucket(_options.MaxFramesPerSecond, _options.MaxFramesPerSecond, Stopwatch.GetTimestamp());
            TokenBucket byteBucket = new TokenBucket(_options.MaxBytesPerSecond, _options.MaxBytesPerSecond, Stopwatch.GetTimestamp());
            TokenBucket mediaBucket = new TokenBucket(_options.MediaBytesPerSecond, _options.MediaBurstBytes, Stopwatch.GetTimestamp());
            int violations = 0;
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
                        VoiceFrameType type = (VoiceFrameType)header[0];
                        int length = (header[1] << 8) | header[2];
                        if (type == VoiceFrameType.Audio)
                        {
                            if (!VoiceProtocol.IsValidAudioPayloadLength(length))
                            {
                                Close(VoiceCloseReason.ProtocolViolation);
                                return;
                            }
                        }
                        else if (type == VoiceFrameType.Media)
                        {
                            if (length > VoiceProtocol.MaxMediaPayload)
                            {
                                Close(VoiceCloseReason.ProtocolViolation);
                                return;
                            }
                        }
                        else if (type == VoiceFrameType.Ping)
                        {
                            if (length > VoiceProtocol.MaxPingBytes)
                            {
                                Close(VoiceCloseReason.ProtocolViolation);
                                return;
                            }
                        }
                        else
                        {
                            Close(VoiceCloseReason.ProtocolViolation);
                            return;
                        }
                        if (!await VoiceProtocol.ReadExactAsync(_stream, payload, 0, length, idle.Token).ConfigureAwait(false))
                        {
                            return;
                        }
                        if (type == VoiceFrameType.Ping)
                        {
                            _queue.Enqueue(VoiceProtocol.BuildFrame(VoiceFrameType.Pong, payload.AsSpan(0, length)));
                            SignalWriter();
                            continue;
                        }
                        if (type == VoiceFrameType.Media)
                        {
                            if (!VoiceProtocol.IsValidMediaPayload(payload.AsSpan(0, length)))
                            {
                                Close(VoiceCloseReason.ProtocolViolation);
                                return;
                            }
                            _metrics.CountMediaFrameIn();
                            if (!mediaBucket.TryTake(length, Stopwatch.GetTimestamp()))
                            {
                                // Media over its own limit is dropped, never fatal: audio keeps flowing and the connection stays open.
                                _metrics.CountMediaRateDrop();
                                continue;
                            }
                            byte[] mediaFrame = VoiceProtocol.BuildMediaOut(_userIdAscii, payload.AsSpan(0, length));
                            int mediaDropped;
                            int mediaDelivered = room.ForwardMedia(UserId, mediaFrame, out mediaDropped);
                            _metrics.CountMediaForwarded(mediaDelivered);
                            _metrics.CountMediaQueueDrop(mediaDropped);
                            continue;
                        }
                        _metrics.CountFrameIn(length);
                        long now = Stopwatch.GetTimestamp();
                        if (!frameBucket.TryTake(1, now) || !byteBucket.TryTake(length, now))
                        {
                            _metrics.CountRateDrop();
                            violations++;
                            if (violations > _options.MaxRateViolations)
                            {
                                Close(VoiceCloseReason.RateLimited);
                                return;
                            }
                            continue;
                        }
                        byte[] frame = VoiceProtocol.BuildAudioOut(_userIdAscii, payload.AsSpan(0, length));
                        int dropped;
                        int delivered = room.Forward(UserId, frame, out dropped);
                        _metrics.CountForwarded(delivered, dropped);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected: Close() cancels _closeCts to unblock this read (kick, replace, invalidate, room close, server
                    // shutdown, write failure), and the idle timer cancels it when the client sends nothing. Not a fault, so
                    // one Warning with the ids and the reason and no exception text or stack.
                    if (!_closeCts.IsCancellationRequested)
                    {
                        Close(VoiceCloseReason.IdleTimeout);
                    }
                    LogMessage.Warning("Voice read loop ended by close or idle timeout", (RelayLogFields.ConnectionId, ConnectionId), (RelayLogFields.UserId, UserId), (RelayLogFields.RoomId, RoomId), ("reason", CloseReason.ToString()));
                }
                catch (IOException ex)
                {
                    LogMessage.Warning("Voice read failed", ex, (RelayLogFields.ConnectionId, ConnectionId), (RelayLogFields.UserId, UserId), (RelayLogFields.RoomId, RoomId));
                }
                catch (ObjectDisposedException ex)
                {
                    LogMessage.Warning("Voice read on a disposed stream", ex, (RelayLogFields.ConnectionId, ConnectionId), (RelayLogFields.UserId, UserId), (RelayLogFields.RoomId, RoomId));
                }
            }
        }

        private void SignalWriter()
        {
            _wake.Writer.TryWrite(true);
        }

        private bool TryDequeue([NotNullWhen(true)] out byte[]? frame)
        {
            if (_queue.TryDequeue(out frame))
            {
                return true;
            }

            return _mediaQueue.TryDequeue(out frame);
        }

        private async Task WriteFrameAsync(byte[] buffer, int count, CancellationTokenSource writeCts)
        {
            writeCts.CancelAfter(_options.WriteTimeout);
            await _stream.WriteAsync(buffer.AsMemory(0, count), writeCts.Token).ConfigureAwait(false);
            writeCts.CancelAfter(Timeout.InfiniteTimeSpan);
            // Counted after the awaited write returns, at the one place every queued frame leaves through, so a timed-out or failed write is not counted as sent.
            _metrics.CountBytesOut(count);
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
                        while (TryDequeue(out frame))
                        {
                            if (frame.Length > CoalesceBufferSize - used)
                            {
                                if (used > 0)
                                {
                                    await WriteFrameAsync(buffer, used, writeCts).ConfigureAwait(false);
                                    used = 0;
                                }
                                if (frame.Length > CoalesceBufferSize)
                                {
                                    // A media frame is larger than the coalesce buffer: write it on its own.
                                    await WriteFrameAsync(frame, frame.Length, writeCts).ConfigureAwait(false);
                                    continue;
                                }
                            }
                            Buffer.BlockCopy(frame, 0, buffer, used, frame.Length);
                            used += frame.Length;
                            if (used == CoalesceBufferSize)
                            {
                                break;
                            }
                        }
                        if (used > 0)
                        {
                            await WriteFrameAsync(buffer, used, writeCts).ConfigureAwait(false);
                            continue;
                        }
                        if (_queue.IsCompleted && _mediaQueue.IsCompleted)
                        {
                            break;
                        }
                        await _wake.Reader.ReadAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                    VoiceProtocol.WriteHeader(buffer, VoiceFrameType.Closing, 1);
                    buffer[VoiceProtocol.HeaderSize] = (byte)CloseReason;
                    await WriteFrameAsync(buffer, VoiceProtocol.HeaderSize + 1, writeCts).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex)
                {
                    Close(VoiceCloseReason.WriteTimeout);
                    LogMessage.Warning("Voice write timed out", ex, (RelayLogFields.ConnectionId, ConnectionId));
                }
                catch (IOException ex)
                {
                    Close(VoiceCloseReason.RemoteClosed);
                    LogMessage.Warning("Voice write failed", ex, (RelayLogFields.ConnectionId, ConnectionId));
                }
                catch (ObjectDisposedException ex)
                {
                    Close(VoiceCloseReason.RemoteClosed);
                    LogMessage.Warning("Voice write on a disposed stream", ex, (RelayLogFields.ConnectionId, ConnectionId));
                }
                finally
                {
                    await _closeCts.CancelAsync().ConfigureAwait(false);
                    await _stream.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
    }
}
