// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>
    /// Per-process ban store with expiry and a size cap (oldest-expiring bans are dropped first when full).
    /// </summary>
    public sealed class InMemoryBanStore : IBanStore
    {
        /// <summary>The most bans held at once.</summary>
        public const int MaxBans = 100000;

        private readonly ConcurrentDictionary<string, BanRecord> _bans = new ConcurrentDictionary<string, BanRecord>(StringComparer.Ordinal);
        private readonly Func<DateTimeOffset> _clock;

        /// <summary>Initializes a store that uses the system clock.</summary>
        public InMemoryBanStore() : this(() => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Initializes a store with a custom clock (tests).</summary>
        /// <param name="clock">The clock.</param>
        public InMemoryBanStore(Func<DateTimeOffset> clock)
        {
            ArgumentNullException.ThrowIfNull(clock);
            _clock = clock;
        }

        /// <summary>Gets the number of stored bans, expired ones included until read or swept.</summary>
        public int Count
        {
            get { return _bans.Count; }
        }

        /// <inheritdoc />
        public Task BanAsync(string ip, string reason, BanCategory category, string? path, string? userAgent, TimeSpan duration, CancellationToken cancellationToken)
        {
            DateTimeOffset now = _clock();
            if (_bans.Count >= MaxBans && !_bans.ContainsKey(ip))
            {
                Evict(now);
            }
            DateTimeOffset expires = duration >= DateTimeOffset.MaxValue - now ? DateTimeOffset.MaxValue : now + duration;
            _bans.AddOrUpdate(
                ip,
                new BanRecord { Ip = ip, Reason = reason, Category = category, Path = path, UserAgent = userAgent, CreatedAt = now, ExpiresAt = expires },
                (key, existing) => new BanRecord { Ip = key, Reason = reason, Category = category, Path = path, UserAgent = userAgent, CreatedAt = existing.CreatedAt, ExpiresAt = existing.ExpiresAt > expires ? existing.ExpiresAt : expires });
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<BanRecord?> GetBanAsync(string ip, CancellationToken cancellationToken)
        {
            BanRecord? record;
            if (_bans.TryGetValue(ip, out record))
            {
                if (record.ExpiresAt > _clock())
                {
                    return Task.FromResult<BanRecord?>(record);
                }
                BanRecord? removed;
                _bans.TryRemove(ip, out removed);
            }
            return Task.FromResult<BanRecord?>(null);
        }

        /// <inheritdoc />
        public Task UnbanAsync(string ip, CancellationToken cancellationToken)
        {
            BanRecord? removed;
            _bans.TryRemove(ip, out removed);
            return Task.CompletedTask;
        }

        private void Evict(DateTimeOffset now)
        {
            foreach (KeyValuePair<string, BanRecord> pair in _bans)
            {
                if (pair.Value.ExpiresAt <= now)
                {
                    BanRecord? removed;
                    _bans.TryRemove(pair.Key, out removed);
                }
            }
            if (_bans.Count >= MaxBans)
            {
                string? oldest = null;
                DateTimeOffset oldestExpiry = DateTimeOffset.MaxValue;
                foreach (KeyValuePair<string, BanRecord> pair in _bans)
                {
                    if (pair.Value.ExpiresAt < oldestExpiry)
                    {
                        oldestExpiry = pair.Value.ExpiresAt;
                        oldest = pair.Key;
                    }
                }
                if (oldest != null)
                {
                    BanRecord? removed;
                    _bans.TryRemove(oldest, out removed);
                }
            }
        }
    }
}
