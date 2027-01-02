// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

using static AnointedAutomation.Cryptography.AesGcm256;
using static AnointedAutomation.Cryptography.ChannelTime;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The group channel keys of every epoch this device still needs. Epochs start at 1; the newest key encrypts and
    /// the older ones stay readable for a while. The serialized form is not encrypted, so the caller must protect it at
    /// rest (for example with <see cref="BlobCrypto"/>).
    /// </summary>
    public sealed class ChannelKeyring : IDisposable
    {

        /// <summary>
        /// The largest epoch a keyring accepts.
        /// </summary>
        public const uint MaxEpoch = 1000000;

        /// <summary>
        /// The number of days after which an epoch is pruned.
        /// </summary>
        public const int RetainDays = 30;

        /// <summary>
        /// The newest number of epochs a prune keeps regardless of age.
        /// </summary>
        public const int RetainNewestEpochs = 20;

        /// <summary>
        /// The number of days after which a rotation is due.
        /// </summary>
        public const int RotationIntervalDays = 7;
        private readonly SortedDictionary<uint, KeyEntry> _entries = new SortedDictionary<uint, KeyEntry>();
        private readonly System.Threading.Lock _lock = new System.Threading.Lock();
        private bool _disposed;
        private uint _latestEpoch;

        /// <summary>
        /// Gets the newest epoch held, or 0 when the keyring is empty.
        /// </summary>
        public uint LatestEpoch
        {
            get
            {
                lock (_lock)
                {
                    return _latestEpoch;
                }
            }
        }

        /// <summary>
        /// Zeroes every key held.
        /// </summary>
        public void Dispose()
        {
            lock (_lock)
            {
                if (_disposed)
                {
                    return;
                }

                foreach (KeyValuePair<uint, KeyEntry> pair in _entries)
                {
                    CryptographicOperations.ZeroMemory(pair.Value.Key);
                }

                _entries.Clear();
                _latestEpoch = 0;
                _disposed = true;
            }
        }

        /// <summary>
        /// Parses a keyring produced by <see cref="ToBytes"/>.
        /// </summary>
        /// <param name="bytes">The serialized keyring.</param>
        /// <returns>The keyring, or null when the bytes are malformed.</returns>
        public static ChannelKeyring? FromBytes(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length < 4)
            {
                return null;
            }

            uint count = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(0, 4));
            if (count > (uint)((bytes.Length - 4) / (4 + 8 + KeyLength)) || 4 + (long)count * (4 + 8 + KeyLength) != bytes.Length)
            {
                return null;
            }

            ChannelKeyring keyring = new ChannelKeyring();
            HashSet<uint> seen = new HashSet<uint>();
            int offset = 4;
            for (uint index = 0; index < count; index++)
            {
                uint epoch = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(offset, 4));
                offset += 4;
                long created = BinaryPrimitives.ReadInt64BigEndian(bytes.Slice(offset, 8));
                offset += 8;
                if (epoch == 0 || epoch > MaxEpoch || !seen.Add(epoch))
                {
                    keyring.Dispose();
                    return null;
                }

                keyring.Set(epoch, bytes.Slice(offset, KeyLength), created);
                offset += KeyLength;
            }

            return keyring;
        }

        /// <summary>
        /// Removes keys older than <see cref="RetainDays"/> and beyond the newest <see cref="RetainNewestEpochs"/>.
        /// The newest epoch is never removed.
        /// </summary>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        public void Prune(long nowUnixSeconds)
        {
            lock (_lock)
            {
                if (_disposed || _entries.Count <= 1)
                {
                    return;
                }

                long cutoff = nowUnixSeconds - RetainDays * SecondsPerDay;
                List<uint> epochs = new List<uint>(_entries.Keys);
                int count = epochs.Count;
                for (int index = 0; index < count; index++)
                {
                    uint epoch = epochs[index];
                    if (epoch == _latestEpoch)
                    {
                        continue;
                    }

                    bool beyondNewest = index < count - RetainNewestEpochs;
                    KeyEntry entry = _entries[epoch];
                    bool tooOld = entry.CreatedUnixSeconds < cutoff;
                    if (beyondNewest || tooOld)
                    {
                        CryptographicOperations.ZeroMemory(entry.Key);
                        _entries.Remove(epoch);
                    }
                }
            }
        }

        /// <summary>
        /// Creates a random key for the next epoch, adds it and returns the new epoch number.
        /// </summary>
        /// <param name="nowUnixSeconds">The creation time in Unix seconds.</param>
        /// <returns>The new epoch.</returns>
        /// <exception cref="InvalidOperationException">The keyring already holds <see cref="MaxEpoch"/>.</exception>
        /// <exception cref="ObjectDisposedException">The keyring was disposed.</exception>
        public uint Rotate(long nowUnixSeconds)
        {
            lock (_lock)
            {
                ThrowIfDisposed();
                if (_latestEpoch >= MaxEpoch)
                {
                    throw new InvalidOperationException("The keyring reached its maximum epoch.");
                }

                uint next = _latestEpoch + 1;
                byte[] key = SecretBuffer.Allocate(KeyLength);
                RandomNumberGenerator.Fill(key);
                KeyEntry? existing;
                if (_entries.TryGetValue(next, out existing))
                {
                    CryptographicOperations.ZeroMemory(existing.Key);
                }

                _entries[next] = new KeyEntry(next, nowUnixSeconds, key);
                _latestEpoch = next;
                return next;
            }
        }

        /// <summary>
        /// Says whether the newest key is old enough to rotate.
        /// </summary>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <returns>True when the keyring is empty or the newest key is <see cref="RotationIntervalDays"/> days old.</returns>
        public bool RotationDue(long nowUnixSeconds)
        {
            lock (_lock)
            {
                if (_entries.Count == 0)
                {
                    return true;
                }

                KeyEntry entry = _entries[_latestEpoch];
                return nowUnixSeconds - entry.CreatedUnixSeconds >= RotationIntervalDays * SecondsPerDay;
            }
        }

        /// <summary>Prunes in-memory keys on each tick until cancelled or the ring is disposed.</summary>
        /// <param name="interval">Time between checks. The first check occurs after one interval.</param>
        /// <param name="cancellationToken">Cancel and await the task before shutting down the host.</param>
        /// <returns>The running cleanup task. Cancellation cancels the task.</returns>
        public async Task RunCleanupAsync(TimeSpan interval, CancellationToken cancellationToken)
        {
            using PeriodicTimer timer = new PeriodicTimer(interval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                lock (_lock)
                {
                    if (_disposed)
                    {
                        return;
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    Prune(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                }
            }
        }

        /// <summary>
        /// Adds or replaces the key of an epoch.
        /// </summary>
        /// <param name="epoch">The epoch, 1 to <see cref="MaxEpoch"/>.</param>
        /// <param name="key32">The 32 byte channel key.</param>
        /// <param name="createdUnixSeconds">The key creation time in Unix seconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">The epoch is 0 or above <see cref="MaxEpoch"/>.</exception>
        /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
        /// <exception cref="ObjectDisposedException">The keyring was disposed.</exception>
        public void Set(uint epoch, ReadOnlySpan<byte> key32, long createdUnixSeconds)
        {
            ValidateEpoch(epoch);
            if (key32.Length != KeyLength)
            {
                throw new ArgumentException("A channel key must be 32 bytes.", nameof(key32));
            }

            byte[] copy = SecretBuffer.Allocate(KeyLength);
            key32.CopyTo(copy);
            lock (_lock)
            {
                ThrowIfDisposed();
                KeyEntry? existing;
                if (_entries.TryGetValue(epoch, out existing))
                {
                    CryptographicOperations.ZeroMemory(existing.Key);
                }

                _entries[epoch] = new KeyEntry(epoch, createdUnixSeconds, copy);
                if (epoch > _latestEpoch)
                {
                    _latestEpoch = epoch;
                }
            }
        }

        /// <summary>
        /// Serializes the keyring: a big-endian count, then per entry the epoch, the creation time and the 32 byte key.
        /// The bytes are not encrypted; protect them at rest.
        /// </summary>
        /// <returns>The serialized keyring.</returns>
        /// <exception cref="ObjectDisposedException">The keyring was disposed.</exception>
        public byte[] ToBytes()
        {
            lock (_lock)
            {
                ThrowIfDisposed();
                byte[] bytes = new byte[4 + _entries.Count * (4 + 8 + KeyLength)];
                BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(0, 4), (uint)_entries.Count);
                int offset = 4;
                foreach (KeyValuePair<uint, KeyEntry> pair in _entries)
                {
                    BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(offset, 4), pair.Key);
                    offset += 4;
                    BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(offset, 8), pair.Value.CreatedUnixSeconds);
                    offset += 8;
                    pair.Value.Key.CopyTo(bytes.AsSpan(offset, KeyLength));
                    offset += KeyLength;
                }

                return bytes;
            }
        }

        /// <summary>
        /// Copies the key of an epoch into the destination.
        /// </summary>
        /// <param name="epoch">The epoch.</param>
        /// <param name="key32">The destination for the 32 byte key.</param>
        /// <returns>True when the epoch is held and the destination is 32 bytes.</returns>
        public bool TryGetKey(uint epoch, Span<byte> key32)
        {
            if (key32.Length != KeyLength)
            {
                return false;
            }

            lock (_lock)
            {
                if (_disposed)
                {
                    return false;
                }

                KeyEntry? entry;
                if (!_entries.TryGetValue(epoch, out entry))
                {
                    return false;
                }

                entry.Key.CopyTo(key32);
                return true;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ChannelKeyring));
            }
        }

        private static void ValidateEpoch(uint epoch)
        {
            if (epoch < 1 || epoch > MaxEpoch)
            {
                throw new ArgumentOutOfRangeException(nameof(epoch), "An epoch is 1 to " + MaxEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
            }
        }

        private sealed class KeyEntry
        {
            internal KeyEntry(uint epoch, long createdUnixSeconds, byte[] key)
            {
                Epoch = epoch;
                CreatedUnixSeconds = createdUnixSeconds;
                Key = key;
            }

            internal long CreatedUnixSeconds { get; }

            internal uint Epoch { get; }

            internal byte[] Key { get; }
        }
    }
}
