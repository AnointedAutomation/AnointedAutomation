// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// A thread-safe in-memory <see cref="IChatStore"/> for tests and small single-process deployments. Devices, queues
    /// and reports live only as long as the process.
    /// </summary>
    public sealed class InMemoryChatStore : IChatStore
    {
        private readonly ChatRelayOptions _options;
        private readonly TimeProvider _time;
        private readonly ConcurrentDictionary<string, DeviceRecord> _devices = new ConcurrentDictionary<string, DeviceRecord>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _userDevices = new ConcurrentDictionary<string, ConcurrentDictionary<string, byte>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, DeviceQueue> _queues = new ConcurrentDictionary<string, DeviceQueue>(StringComparer.Ordinal);
        private readonly Dictionary<string, ChatReport> _reports = new Dictionary<string, ChatReport>(StringComparer.Ordinal);
        private readonly object _reportGate = new object();

        /// <summary>Creates the store from the relay limits, using the system clock.</summary>
        /// <param name="options">The relay limits.</param>
        public InMemoryChatStore(ChatRelayOptions options)
            : this(options, TimeProvider.System)
        {
        }

        /// <summary>Creates the store from the relay limits and a clock, so queue expiry and report times are testable.</summary>
        /// <param name="options">The relay limits.</param>
        /// <param name="timeProvider">The clock.</param>
        public InMemoryChatStore(ChatRelayOptions options, TimeProvider timeProvider)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(timeProvider);
            _options = options;
            _time = timeProvider;
        }

        /// <inheritdoc/>
        public Task<ChatStatus> PublishBundleAsync(string userId, string deviceId, ChatBundle bundle, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (bundle == null || string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(deviceId))
            {
                return Task.FromResult(ChatStatus.Malformed);
            }

            if (_devices.TryGetValue(deviceId, out DeviceRecord? existing))
            {
                lock (existing.Gate)
                {
                    if (!string.Equals(existing.UserId, userId, StringComparison.Ordinal)
                        || CryptographicOperations.FixedTimeEquals(existing.IdentityKey, bundle.IdentityKey.Span) == false)
                    {
                        return Task.FromResult(ChatStatus.IdentityMismatch);
                    }

                    existing.ReplaceBundle(bundle);
                    return Task.FromResult(ChatStatus.Ok);
                }
            }

            ConcurrentDictionary<string, byte> owned = _userDevices.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal));
            if (owned.Count >= _options.MaxDevicesPerUser)
            {
                return Task.FromResult(ChatStatus.TooManyRecipients);
            }

            owned.TryAdd(deviceId, 0);
            DeviceRecord record = new DeviceRecord(userId, deviceId, bundle);
            if (_devices.TryAdd(deviceId, record) == false)
            {
                owned.TryRemove(deviceId, out _);
                return PublishBundleAsync(userId, deviceId, bundle, ct);
            }

            return Task.FromResult(ChatStatus.Ok);
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<ChatDeviceBundle>> ClaimBundlesAsync(string userId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            List<ChatDeviceBundle> result = new List<ChatDeviceBundle>();
            if (_userDevices.TryGetValue(userId, out ConcurrentDictionary<string, byte>? owned) == false)
            {
                return Task.FromResult<IReadOnlyList<ChatDeviceBundle>>(result);
            }

            List<string> ids = owned.Keys.ToList();
            ids.Sort(StringComparer.Ordinal);
            for (int index = 0; index < ids.Count; index++)
            {
                if (_devices.TryGetValue(ids[index], out DeviceRecord? device) == false)
                {
                    continue;
                }

                result.Add(device.ClaimBundle());
            }

            return Task.FromResult<IReadOnlyList<ChatDeviceBundle>>(result);
        }

        /// <inheritdoc/>
        public Task<ChatStatus> EnqueueAsync(string deviceId, ChatQueuedMessage message, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(deviceId) || message == null)
            {
                return Task.FromResult(ChatStatus.Malformed);
            }

            DeviceQueue queue = _queues.GetOrAdd(deviceId, _ => new DeviceQueue());
            lock (queue.Gate)
            {
                DropExpired(queue);
                if (queue.Messages.Count >= _options.MaxQueuedPerDevice)
                {
                    return Task.FromResult(ChatStatus.QueueFull);
                }

                queue.Messages.Add(message);
            }

            return Task.FromResult(ChatStatus.Ok);
        }

        /// <inheritdoc/>
        public Task<bool> CanEnqueueAsync(string deviceId, int count, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(deviceId) || count < 1)
            {
                return Task.FromResult(false);
            }

            if (_queues.TryGetValue(deviceId, out DeviceQueue? queue) == false)
            {
                return Task.FromResult(count <= _options.MaxQueuedPerDevice);
            }

            lock (queue.Gate)
            {
                DropExpired(queue);
                return Task.FromResult(queue.Messages.Count + count <= _options.MaxQueuedPerDevice);
            }
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<ChatQueuedMessage>> PeekQueueAsync(string deviceId, int max, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            List<ChatQueuedMessage> result = new List<ChatQueuedMessage>();
            if (max < 1 || _queues.TryGetValue(deviceId, out DeviceQueue? queue) == false)
            {
                return Task.FromResult<IReadOnlyList<ChatQueuedMessage>>(result);
            }

            lock (queue.Gate)
            {
                DropExpired(queue);
                int count = Math.Min(max, queue.Messages.Count);
                for (int index = 0; index < count; index++)
                {
                    result.Add(queue.Messages[index]);
                }
            }

            return Task.FromResult<IReadOnlyList<ChatQueuedMessage>>(result);
        }

        /// <inheritdoc/>
        public Task AcknowledgeAsync(string deviceId, ReadOnlyMemory<byte> messageId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (_queues.TryGetValue(deviceId, out DeviceQueue? queue) == false)
            {
                return Task.CompletedTask;
            }

            lock (queue.Gate)
            {
                for (int index = 0; index < queue.Messages.Count; index++)
                {
                    if (queue.Messages[index].MessageId.Span.SequenceEqual(messageId.Span))
                    {
                        queue.Messages.RemoveAt(index);
                        break;
                    }
                }
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task<string?> FindUserOfDeviceAsync(string deviceId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (_devices.TryGetValue(deviceId, out DeviceRecord? device))
            {
                return Task.FromResult<string?>(device.UserId);
            }

            return Task.FromResult<string?>(null);
        }

        /// <inheritdoc/>
        public Task<string> SubmitReportAsync(ChatReport report, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(report);
            string dedupeKey = report.ReporterUserId + "|" + Convert.ToHexString(report.MessageId.Span);
            lock (_reportGate)
            {
                if (_reports.TryGetValue(dedupeKey, out ChatReport? existing))
                {
                    return Task.FromResult(existing.Id);
                }

                report.Id = Guid.NewGuid().ToString("N");
                report.State = ChatReportState.Open;
                report.CreatedUtc = _time.GetUtcNow();
                _reports[dedupeKey] = report;
                return Task.FromResult(report.Id);
            }
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<ChatReportSummary>> ListReportsAsync(ChatReportState state, string? afterId, int pageSize, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            List<ChatReport> all;
            lock (_reportGate)
            {
                all = _reports.Values.ToList();
            }

            List<ChatReport> filtered = new List<ChatReport>();
            foreach (ChatReport report in all)
            {
                if (report.State == state)
                {
                    filtered.Add(report);
                }
            }

            filtered.Sort(static (left, right) =>
            {
                int byTime = right.CreatedUtc.CompareTo(left.CreatedUtc);
                return byTime != 0 ? byTime : string.CompareOrdinal(right.Id, left.Id);
            });
            List<ChatReportSummary> result = new List<ChatReportSummary>();
            bool after = afterId == null;
            for (int index = 0; index < filtered.Count && result.Count < pageSize; index++)
            {
                ChatReport report = filtered[index];
                if (after == false)
                {
                    if (string.Equals(report.Id, afterId, StringComparison.Ordinal))
                    {
                        after = true;
                    }

                    continue;
                }

                result.Add(new ChatReportSummary(report.Id, report.ReporterUserId, report.SenderUserId, report.SenderDeviceId, report.MessageId.ToArray(), report.ServerTimeMs, report.State, report.CreatedUtc));
            }

            return Task.FromResult<IReadOnlyList<ChatReportSummary>>(result);
        }

        /// <inheritdoc/>
        public Task<ChatReport?> GetReportAsync(string reportId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            lock (_reportGate)
            {
                foreach (ChatReport report in _reports.Values)
                {
                    if (string.Equals(report.Id, reportId, StringComparison.Ordinal))
                    {
                        return Task.FromResult<ChatReport?>(report);
                    }
                }
            }

            return Task.FromResult<ChatReport?>(null);
        }

        /// <inheritdoc/>
        public Task<bool> ResolveReportAsync(string reportId, ChatReportState newState, string resolvedBy, string note, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(resolvedBy))
            {
                return Task.FromResult(false);
            }

            lock (_reportGate)
            {
                foreach (ChatReport report in _reports.Values)
                {
                    if (string.Equals(report.Id, reportId, StringComparison.Ordinal))
                    {
                        report.State = newState;
                        return Task.FromResult(true);
                    }
                }
            }

            return Task.FromResult(false);
        }

        private void DropExpired(DeviceQueue queue)
        {
            long nowMs = _time.GetUtcNow().ToUnixTimeMilliseconds();
            long oldest = nowMs - (long)_options.QueueTimeToLive.TotalMilliseconds;
            while (queue.Messages.Count > 0 && queue.Messages[0].ServerTimeMs < oldest)
            {
                queue.Messages.RemoveAt(0);
            }
        }

        private sealed class DeviceRecord
        {
            internal DeviceRecord(string userId, string deviceId, ChatBundle bundle)
            {
                UserId = userId;
                DeviceId = deviceId;
                IdentityKey = bundle.IdentityKey.ToArray();
                Gate = new object();
                ReplaceBundle(bundle);
            }

            internal ChatBundle? Bundle { get; private set; }

            internal string DeviceId { get; }

            internal object Gate { get; }

            internal byte[] IdentityKey { get; }

            internal Queue<OneTimePrekey> OneTimePrekeys { get; } = new Queue<OneTimePrekey>();

            internal string UserId { get; }

            internal ChatDeviceBundle ClaimBundle()
            {
                lock (Gate)
                {
                    ChatBundle bundle = Bundle!;
                    uint? oneTimeId = null;
                    byte[]? oneTimePublic = null;
                    if (OneTimePrekeys.Count > 0)
                    {
                        OneTimePrekey prekey = OneTimePrekeys.Dequeue();
                        oneTimeId = prekey.Id;
                        oneTimePublic = prekey.PublicKey;
                    }

                    return new ChatDeviceBundle(DeviceId, bundle.IdentityKey.ToArray(), bundle.RegistrationId, bundle.SignedPrekeyId, bundle.SignedPrekey.ToArray(), bundle.SignedPrekeySignature.ToArray(), oneTimeId, oneTimePublic);
                }
            }

            internal void ReplaceBundle(ChatBundle bundle)
            {
                Bundle = bundle;
                OneTimePrekeys.Clear();
                for (int index = 0; index < bundle.OneTimePrekeyIds.Count; index++)
                {
                    OneTimePrekeys.Enqueue(new OneTimePrekey(bundle.OneTimePrekeyIds[index], bundle.OneTimePrekeyPublicKeys[index]));
                }
            }
        }

        private sealed class OneTimePrekey
        {
            internal OneTimePrekey(uint id, byte[] publicKey)
            {
                Id = id;
                PublicKey = (byte[])publicKey.Clone();
            }

            internal uint Id { get; }

            internal byte[] PublicKey { get; }
        }

        private sealed class DeviceQueue
        {
            internal object Gate { get; } = new object();

            internal List<ChatQueuedMessage> Messages { get; } = new List<ChatQueuedMessage>();
        }
    }
}
