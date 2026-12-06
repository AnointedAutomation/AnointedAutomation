// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Remembers nonces for as long as their signature could be replayed, so a captured signed request cannot be
    /// sent twice. Bounded: expired entries are swept first and, if the table is still full, a new nonce is rejected
    /// (fail closed) rather than accepted without a record.
    /// </summary>
    public sealed class WebBotAuthNonceGuard
    {
        private readonly ConcurrentDictionary<string, DateTimeOffset> _seen = new ConcurrentDictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        private readonly int _capacity;
        private readonly Func<DateTimeOffset> _clock;
        private DateTimeOffset _nextSweep = DateTimeOffset.MinValue;

        /// <summary>Creates a guard with the default capacity of 10000.</summary>
        public WebBotAuthNonceGuard()
            : this(10000, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Creates a guard.</summary>
        /// <param name="capacity">The most nonces remembered.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
        public WebBotAuthNonceGuard(int capacity)
            : this(capacity, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Creates a guard with an injectable clock (tests).</summary>
        /// <param name="capacity">The most nonces remembered.</param>
        /// <param name="clock">The clock.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="clock"/> is null.</exception>
        public WebBotAuthNonceGuard(int capacity, Func<DateTimeOffset> clock)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            _capacity = capacity;
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            _clock = clock;
        }

        /// <summary>The number of nonces remembered.</summary>
        public int Count
        {
            get { return _seen.Count; }
        }

        /// <summary>
        /// Records a nonce. Returns false when it has already been seen and has not expired, which means the
        /// request is a replay.
        /// </summary>
        /// <param name="nonce">The nonce from the signature parameters.</param>
        /// <param name="expiresAt">When the nonce may be forgotten.</param>
        /// <returns>True when the nonce is new and was recorded.</returns>
        /// <exception cref="ArgumentException"><paramref name="nonce"/> is null or blank.</exception>
        public bool TryAccept(string nonce, DateTimeOffset expiresAt)
        {
            if (string.IsNullOrWhiteSpace(nonce))
            {
                throw new ArgumentException("A nonce is required.", nameof(nonce));
            }
            DateTimeOffset now = _clock();
            DateTimeOffset existing;
            if (_seen.TryGetValue(nonce, out existing))
            {
                if (existing > now)
                {
                    return false;
                }
                _seen.TryRemove(nonce, out existing);
            }
            SweepIfNeeded(now);
            if (_seen.Count >= _capacity)
            {
                return false;
            }
            return _seen.TryAdd(nonce, expiresAt > now ? expiresAt : now);
        }

        private void SweepIfNeeded(DateTimeOffset now)
        {
            if (_seen.Count < _capacity || now < _nextSweep)
            {
                return;
            }
            _nextSweep = now.AddMinutes(1);
            List<string> expired = new List<string>();
            foreach (KeyValuePair<string, DateTimeOffset> entry in _seen)
            {
                if (entry.Value <= now)
                {
                    expired.Add(entry.Key);
                }
            }
            foreach (string key in expired)
            {
                DateTimeOffset removed;
                _seen.TryRemove(key, out removed);
            }
        }
    }
}
