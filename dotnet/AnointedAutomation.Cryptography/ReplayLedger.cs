// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using System.Text.Unicode;

using static AnointedAutomation.Cryptography.ChannelTime;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Remembers the channel messages already accepted, so the same ciphertext cannot be opened twice. Entries expire
    /// after <see cref="ExpireDays"/> days and the ledger holds at most <see cref="Capacity"/> of them, evicting the
    /// oldest when it is full. One lock makes it safe across receive threads; the serialized form is not encrypted.
    /// </summary>
    public sealed class ReplayLedger
    {
        /// <summary>
        /// The largest number of entries the ledger holds.
        /// </summary>
        public const int Capacity = 100000;

        /// <summary>
        /// The number of days after which a claimed message id may be claimed again.
        /// </summary>
        public const int ExpireDays = 30;

        private const int MessageIdLength = 16;
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly System.Threading.Lock _lock = new System.Threading.Lock();
        private readonly Queue<string> _order = new Queue<string>();

        /// <summary>
        /// Gets the number of entries held.
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _entries.Count;
                }
            }
        }

        /// <summary>
        /// Claims a message id for a channel, sender user and sender device. Returns false when the same key was
        /// already claimed and has not expired.
        /// </summary>
        /// <param name="channelId">The channel identifier.</param>
        /// <param name="senderUserId">The sender user identifier.</param>
        /// <param name="senderDeviceId">The sender device identifier.</param>
        /// <param name="messageId16">The 16 byte message identifier.</param>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <returns>True when the claim is new or the previous claim expired.</returns>
        public bool Claim(string channelId, string senderUserId, string senderDeviceId, ReadOnlySpan<byte> messageId16, long nowUnixSeconds)
        {
            if (channelId == null || senderUserId == null || senderDeviceId == null || messageId16.Length != MessageIdLength)
            {
                return false;
            }

            string key = BuildKey(channelId, senderUserId, senderDeviceId, messageId16);
            lock (_lock)
            {
                Entry? entry;
                if (_entries.TryGetValue(key, out entry))
                {
                    if (nowUnixSeconds - entry.ClaimedUnixSeconds <= ExpireDays * SecondsPerDay)
                    {
                        return false;
                    }

                    entry.ClaimedUnixSeconds = nowUnixSeconds;
                    return true;
                }

                if (_entries.Count >= Capacity)
                {
                    EvictOldestLocked();
                }

                _entries[key] = new Entry(channelId, senderUserId, senderDeviceId, messageId16.ToArray(), nowUnixSeconds);
                _order.Enqueue(key);
                return true;
            }
        }

        /// <summary>
        /// Parses a ledger produced by <see cref="ToBytes"/>.
        /// </summary>
        /// <param name="bytes">The serialized ledger.</param>
        /// <returns>The ledger, or null when the bytes are malformed.</returns>
        public static ReplayLedger? FromBytes(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length < 4)
            {
                return null;
            }

            uint count = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(0, 4));
            if (count > (uint)(bytes.Length / (4 + 4 + 4 + MessageIdLength + 8)))
            {
                return null;
            }

            ReplayLedger ledger = new ReplayLedger();
            int offset = 4;
            for (uint index = 0; index < count; index++)
            {
                if (!ledger.TryReadEntry(bytes, ref offset))
                {
                    return null;
                }
            }

            return offset == bytes.Length ? ledger : null;
        }

        /// <summary>
        /// Serializes the ledger: a big-endian count, then per entry the channel, user and device identifiers, the
        /// 16 byte message id and the claim time.
        /// </summary>
        /// <returns>The serialized ledger, which is not encrypted.</returns>
        public byte[] ToBytes()
        {
            lock (_lock)
            {
                List<Entry> entries = LiveEntriesLocked();
                int size = 4;
                for (int index = 0; index < entries.Count; index++)
                {
                    Entry entry = entries[index];
                    size += 4 + Encoding.UTF8.GetByteCount(entry.ChannelId)
                        + 4 + Encoding.UTF8.GetByteCount(entry.SenderUserId)
                        + 4 + Encoding.UTF8.GetByteCount(entry.SenderDeviceId)
                        + MessageIdLength + 8;
                }

                byte[] bytes = new byte[size];
                BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(0, 4), (uint)entries.Count);
                int offset = 4;
                for (int index = 0; index < entries.Count; index++)
                {
                    Entry entry = entries[index];
                    offset = WriteString(bytes, offset, entry.ChannelId);
                    offset = WriteString(bytes, offset, entry.SenderUserId);
                    offset = WriteString(bytes, offset, entry.SenderDeviceId);
                    entry.MessageId.CopyTo(bytes.AsSpan(offset, MessageIdLength));
                    offset += MessageIdLength;
                    BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(offset, 8), entry.ClaimedUnixSeconds);
                    offset += 8;
                }

                return bytes;
            }
        }

        private static string BuildKey(string channelId, string senderUserId, string senderDeviceId, ReadOnlySpan<byte> messageId16)
        {
            return channelId.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + channelId + "\n"
                + senderUserId + "\n" + senderDeviceId + "\n" + Convert.ToHexString(messageId16);
        }

        private void EvictOldestLocked()
        {
            while (_order.Count > 0)
            {
                string key = _order.Dequeue();
                if (_entries.Remove(key))
                {
                    return;
                }
            }
        }

        private List<Entry> LiveEntriesLocked()
        {
            List<Entry> entries = new List<Entry>(_entries.Count);
            foreach (string key in _order)
            {
                Entry? entry;
                if (_entries.TryGetValue(key, out entry))
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }

        private bool TryReadEntry(ReadOnlySpan<byte> bytes, ref int offset)
        {
            string? channelId;
            string? senderUserId;
            string? senderDeviceId;
            if (!TryReadString(bytes, ref offset, out channelId)
                || !TryReadString(bytes, ref offset, out senderUserId)
                || !TryReadString(bytes, ref offset, out senderDeviceId))
            {
                return false;
            }

            if (string.IsNullOrEmpty(channelId) || string.IsNullOrEmpty(senderUserId) || string.IsNullOrEmpty(senderDeviceId)
                || bytes.Length - offset < MessageIdLength + 8)
            {
                return false;
            }

            byte[] messageId = bytes.Slice(offset, MessageIdLength).ToArray();
            offset += MessageIdLength;
            long claimed = BinaryPrimitives.ReadInt64BigEndian(bytes.Slice(offset, 8));
            offset += 8;
            string key = BuildKey(channelId, senderUserId, senderDeviceId, messageId);
            if (_entries.ContainsKey(key))
            {
                return false;
            }

            _entries[key] = new Entry(channelId, senderUserId, senderDeviceId, messageId, claimed);
            _order.Enqueue(key);
            return true;
        }

        private static bool TryReadString(ReadOnlySpan<byte> bytes, ref int offset, out string? value)
        {
            value = null;
            if (bytes.Length - offset < 4)
            {
                return false;
            }

            uint length = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(offset, 4));
            offset += 4;
            if (length > int.MaxValue || bytes.Length - offset < (int)length)
            {
                return false;
            }

            ReadOnlySpan<byte> text = bytes.Slice(offset, (int)length);
            if (!Utf8.IsValid(text))
            {
                return false;
            }

            value = Encoding.UTF8.GetString(text);

            offset += (int)length;
            return true;
        }

        private static int WriteString(byte[] bytes, int offset, string value)
        {
            int length = Encoding.UTF8.GetByteCount(value);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(offset, 4), (uint)length);
            offset += 4;
            Encoding.UTF8.GetBytes(value, bytes.AsSpan(offset, length));
            return offset + length;
        }

        private sealed class Entry
        {
            internal Entry(string channelId, string senderUserId, string senderDeviceId, byte[] messageId, long claimedUnixSeconds)
            {
                ChannelId = channelId;
                SenderUserId = senderUserId;
                SenderDeviceId = senderDeviceId;
                MessageId = messageId;
                ClaimedUnixSeconds = claimedUnixSeconds;
            }

            internal string ChannelId { get; }

            internal long ClaimedUnixSeconds { get; set; }

            internal byte[] MessageId { get; }

            internal string SenderDeviceId { get; }

            internal string SenderUserId { get; }
        }
    }
}
