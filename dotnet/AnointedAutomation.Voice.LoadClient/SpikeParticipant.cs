// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice.LoadClient
{
    /// <summary>
    /// One simulated voice participant. Sends synthetic 20 ms frames whose first 8 bytes are the send time, so every
    /// participant in this process (same clock) can measure the client to server to client latency of each frame.
    /// </summary>
    internal sealed class SpikeParticipant : IDisposable
    {
        private readonly Dictionary<string, long> _firstArrival = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _lastArrival = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly List<double> _latencies = new List<double>();
        private readonly object _lock = new object();
        private readonly Dictionary<string, long> _received = new Dictionary<string, long>(StringComparer.Ordinal);
        private long _gapsOver200Ms;
        private volatile bool _paused;
        private Task? _receiveTask;

        internal SpikeParticipant(string userId, VoiceClient client)
        {
            UserId = userId;
            Client = client;
        }

        internal VoiceClient Client { get; }

        internal long ClosedAtTicks { get; private set; }

        internal VoiceCloseReason ClosedReason { get; private set; }

        internal long GapsOver200Ms
        {
            get { return Interlocked.Read(ref _gapsOver200Ms); }
        }

        internal bool Paused
        {
            get { return _paused; }
            set { _paused = value; }
        }

        internal Task ReceiveTask
        {
            get
            {
                if (_receiveTask == null)
                {
                    throw new InvalidOperationException("StartReceiving has not been called.");
                }
                return _receiveTask;
            }
        }

        internal string UserId { get; }

        public void Dispose()
        {
            Client.Dispose();
        }

        internal long FirstArrivalFrom(string senderId)
        {
            lock (_lock)
            {
                long ticks;
                return _firstArrival.TryGetValue(senderId, out ticks) ? ticks : 0;
            }
        }

        internal long ReceivedFrom(string senderId)
        {
            lock (_lock)
            {
                long count;
                return _received.TryGetValue(senderId, out count) ? count : 0;
            }
        }

        internal void ResetGaps()
        {
            lock (_lock)
            {
                _lastArrival.Clear();
            }
            Interlocked.Exchange(ref _gapsOver200Ms, 0);
        }

        internal async Task SendLoopAsync(int frameBytes, TimeSpan duration, CancellationToken cancellationToken)
        {
            byte[] opus = new byte[frameBytes];
            uint sequence = 0;
            Stopwatch elapsed = Stopwatch.StartNew();
            using (PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(20)))
            {
                while (elapsed.Elapsed < duration && ClosedReason == VoiceCloseReason.None && await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                {
                    BinaryPrimitives.WriteInt64BigEndian(opus.AsSpan(0, 8), Stopwatch.GetTimestamp());
                    await Client.SendAudioAsync(sequence++, opus, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        internal void StartReceiving(CancellationToken cancellationToken)
        {
            _receiveTask = ReceiveLoopAsync(cancellationToken);
        }

        internal double[] TakeLatencies()
        {
            lock (_lock)
            {
                double[] copy = _latencies.ToArray();
                _latencies.Clear();
                return copy;
            }
        }

        internal long TotalReceived()
        {
            lock (_lock)
            {
                long total = 0;
                foreach (KeyValuePair<string, long> pair in _received)
                {
                    total += pair.Value;
                }
                return total;
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[VoiceProtocol.MaxAudioOutPayload];
            long gapTicks = Stopwatch.Frequency / 5;
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (_paused)
                    {
                        await Task.Delay(50, cancellationToken).ConfigureAwait(false);
                        continue;
                    }
                    VoiceReceivedFrame frame = await Client.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
                    long now = Stopwatch.GetTimestamp();
                    if (!frame.Ok || frame.Type == VoiceFrameType.Closing)
                    {
                        ClosedReason = frame.Type == VoiceFrameType.Closing ? frame.CloseReason : VoiceCloseReason.RemoteClosed;
                        ClosedAtTicks = now;
                        return;
                    }
                    if (frame.Type != VoiceFrameType.AudioOut || frame.SenderId == null || frame.OpusLength < 8)
                    {
                        continue;
                    }
                    long sent = BinaryPrimitives.ReadInt64BigEndian(buffer.AsSpan(frame.OpusOffset, 8));
                    double ms = (now - sent) * 1000.0 / Stopwatch.Frequency;
                    RecordArrival(frame.SenderId, now, gapTicks, ms);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("Receive loop stopped by cancellation for user " + UserId + ".", ex);
            }
            catch (IOException ex)
            {
                ClosedReason = VoiceCloseReason.RemoteClosed;
                ClosedAtTicks = Stopwatch.GetTimestamp();
                LogMessage.Warning("Receive loop ended on an I/O error for user " + UserId + "; the participant is marked remote-closed.", ex);
            }
        }

        private void RecordArrival(string senderId, long now, long gapTicks, double ms)
        {
            lock (_lock)
            {
                _latencies.Add(ms);
                long count;
                _received.TryGetValue(senderId, out count);
                _received[senderId] = count + 1;
                if (count == 0)
                {
                    _firstArrival[senderId] = now;
                }
                long last;
                if (_lastArrival.TryGetValue(senderId, out last) && now - last > gapTicks)
                {
                    Interlocked.Increment(ref _gapsOver200Ms);
                }
                _lastArrival[senderId] = now;
            }
        }
    }
}
