// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Remembers nonces for as long as their signature could be replayed, so a captured signed request cannot be
    /// sent twice. Nonces are kept per signer (agent origin plus key id), each signer with its own bounded table:
    /// expired entries are swept first and, if that signer's table is still full, its new nonce is rejected (fail
    /// closed) rather than accepted without a record. One signer filling its table never blocks another signer.
    /// The number of signers tracked at once is bounded too; signers whose nonces have all expired are dropped.
    /// </summary>
    public sealed class WebBotAuthNonceGuard
    {
        /// <summary>The default most signers (agent origin plus key id) tracked at once.</summary>
        public const int DefaultMaxSigners = 1000;
        private readonly int _capacity;
        private readonly int _maxSigners;
        private readonly Func<DateTimeOffset> _clock;

        private readonly object _gate = new object();
        private readonly Dictionary<string, Partition> _partitions = new Dictionary<string, Partition>(StringComparer.Ordinal);
        private int _count;

        /// <summary>Creates a guard with a capacity of 10000 nonces per signer.</summary>
        public WebBotAuthNonceGuard()
            : this(10000, DefaultMaxSigners, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Creates a guard.</summary>
        /// <param name="capacity">The most nonces remembered per signer.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
        public WebBotAuthNonceGuard(int capacity)
            : this(capacity, DefaultMaxSigners, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Creates a guard with an injectable clock (tests).</summary>
        /// <param name="capacity">The most nonces remembered per signer.</param>
        /// <param name="maxSigners">The most signers tracked at once.</param>
        /// <param name="clock">The clock.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> or <paramref name="maxSigners"/> is not positive.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="clock"/> is null.</exception>
        public WebBotAuthNonceGuard(int capacity, int maxSigners, Func<DateTimeOffset> clock)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            if (maxSigners < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSigners));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            _capacity = capacity;
            _maxSigners = maxSigners;
            _clock = clock;
        }

        /// <summary>The number of nonces remembered across every signer.</summary>
        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _count;
                }
            }
        }

        /// <summary>
        /// Records a nonce for one signer. Returns false when that signer already used it and it has not expired
        /// (a replay), or when that signer's table is full of unexpired nonces.
        /// </summary>
        /// <param name="agent">The verified agent origin.</param>
        /// <param name="keyId">The key id that verified, or null when the key has none.</param>
        /// <param name="nonce">The nonce from the signature parameters.</param>
        /// <param name="expiresAt">When the nonce may be forgotten; the caller bounds it.</param>
        /// <returns>True when the nonce is new and was recorded.</returns>
        /// <exception cref="ArgumentException"><paramref name="agent"/> or <paramref name="nonce"/> is null or blank.</exception>
        public bool TryAccept(string agent, string? keyId, string nonce, DateTimeOffset expiresAt)
        {
            if (string.IsNullOrWhiteSpace(agent))
            {
                throw new ArgumentException("An agent origin is required.", nameof(agent));
            }
            if (string.IsNullOrWhiteSpace(nonce))
            {
                throw new ArgumentException("A nonce is required.", nameof(nonce));
            }
            string signer = agent + "\n" + (keyId == null ? string.Empty : keyId);
            DateTimeOffset now = _clock();
            lock (_gate)
            {
                Partition? partition = GetOrCreatePartition(signer, now);
                if (partition == null)
                {
                    return false;
                }
                if (IsReplay(partition, nonce, now))
                {
                    return false;
                }
                if (IsFull(partition, now))
                {
                    return false;
                }
                RecordNonce(partition, nonce, expiresAt, now);
                return true;
            }
        }

        private Partition? GetOrCreatePartition(string signer, DateTimeOffset now)
        {
            Partition? partition;
            if (!_partitions.TryGetValue(signer, out partition))
            {
                if (_partitions.Count >= _maxSigners)
                {
                    DropExpiredSigners(now);
                    if (_partitions.Count >= _maxSigners)
                    {
                        return null;
                    }
                }
                partition = new Partition();
                _partitions[signer] = partition;
            }
            return partition;
        }

        private bool IsReplay(Partition partition, string nonce, DateTimeOffset now)
        {
            if (partition.Seen.TryGetValue(nonce, out DateTimeOffset existing))
            {
                if (existing > now)
                {
                    return true;
                }
                partition.Seen.Remove(nonce);
                _count--;
            }
            return false;
        }

        private bool IsFull(Partition partition, DateTimeOffset now)
        {
            if (partition.Seen.Count >= _capacity)
            {
                Sweep(partition, now);
                return partition.Seen.Count >= _capacity;
            }
            return false;
        }

        private void RecordNonce(Partition partition, string nonce, DateTimeOffset expiresAt, DateTimeOffset now)
        {
            DateTimeOffset until = expiresAt > now ? expiresAt : now;
            partition.Seen[nonce] = until;
            _count++;
            if (until < partition.earliestExpiry)
            {
                partition.earliestExpiry = until;
            }
        }

        private void DropExpiredSigners(DateTimeOffset now)
        {
            List<string> empty = new List<string>();
            foreach (KeyValuePair<string, Partition> entry in _partitions)
            {
                Sweep(entry.Value, now);
                if (entry.Value.Seen.Count == 0)
                {
                    empty.Add(entry.Key);
                }
            }
            foreach (string signer in empty)
            {
                _partitions.Remove(signer);
            }
        }

        /// <summary>Removes the expired nonces of one signer; skipped until its earliest nonce has expired.</summary>
        private void Sweep(Partition partition, DateTimeOffset now)
        {
            if (partition.earliestExpiry > now)
            {
                return;
            }
            List<string> expired = new List<string>();
            DateTimeOffset earliest = DateTimeOffset.MaxValue;
            foreach (KeyValuePair<string, DateTimeOffset> entry in partition.Seen)
            {
                if (entry.Value <= now)
                {
                    expired.Add(entry.Key);
                }
                else if (entry.Value < earliest)
                {
                    earliest = entry.Value;
                }
            }
            foreach (string key in expired)
            {
                partition.Seen.Remove(key);
            }
            _count -= expired.Count;
            partition.earliestExpiry = earliest;
        }

        private sealed class Partition
        {
            public Dictionary<string, DateTimeOffset> Seen { get; } = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);

            public DateTimeOffset earliestExpiry { get; set; } = DateTimeOffset.MaxValue;
        }
    }
}
