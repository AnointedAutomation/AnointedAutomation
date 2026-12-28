// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Which rule family produced a ban. Only a <see cref="SecretsHoneypot"/> ban is ever answered with the zip bomb.</summary>
    public enum BanCategory
    {
        /// <summary>The category was not set (for example a stored ban that predates categories). Never answered with the zip bomb.</summary>
        Unknown = 0,

        /// <summary>A person or admin banned the IP.</summary>
        Manual = 1,

        /// <summary>The IP requested a honeypot path of the WordPress, Php, Recon or custom category and was banned automatically.</summary>
        Honeypot = 2,

        /// <summary>The IP requested a honeypot path of the Secrets category (.env, .git and similar) and was banned automatically. The only ban the zip bomb die applies to.</summary>
        SecretsHoneypot = 3
    }

    /// <summary>One temporary ban. Every field is filled, so a ban list can always say who, what, when and why.</summary>
    public sealed class BanRecord
    {
        /// <summary>Gets or sets the rule family that banned the IP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public BanCategory Category { get; set; }

        /// <summary>Gets or sets when the ban was created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>Gets or sets when the ban ends.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public DateTimeOffset ExpiresAt { get; set; }

        /// <summary>Gets or sets the banned IP text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string Ip { get; set; }

        /// <summary>Gets or sets the request path that caused the ban (null for a manual ban without one).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Path { get; set; }

        /// <summary>Gets or sets why the IP was banned (the rule that fired and the path).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public required string Reason { get; set; }

        /// <summary>Gets or sets the User-Agent of the request that caused the ban.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? UserAgent { get; set; }
    }

    /// <summary>
    /// Where temporary bans live. The package ships <see cref="InMemoryBanStore"/>; implement this interface over
    /// Mongo, Redis or any shared store to keep bans across restarts and instances. Implementations may throw on
    /// failure: the middleware logs it at Error and applies <see cref="BotDefenseOptions.BlockWhenBanStoreFails"/>.
    /// </summary>
    public interface IBanStore
    {

        /// <summary>
        /// Bans an IP until the duration passes. Banning an already banned IP extends the ban.
        /// <see cref="TimeSpan.MaxValue"/> means a permanent ban: stores must treat it as never expiring (no date arithmetic overflow).
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="reason">Why.</param>
        /// <param name="category">The rule family; stored so the ban list can tell a honeypot ban from a manual one.</param>
        /// <param name="path">The request path that caused the ban, or null.</param>
        /// <param name="userAgent">The User-Agent of that request, or null.</param>
        /// <param name="duration">How long.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>A task.</returns>
        Task BanAsync(string ip, string reason, BanCategory category, string? path, string? userAgent, TimeSpan duration, CancellationToken cancellationToken);
        /// <summary>
        /// Gets the active ban for an IP.
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The active ban, or null when the IP is not banned (expired bans must read as null).</returns>
        Task<BanRecord?> GetBanAsync(string ip, CancellationToken cancellationToken);

        /// <summary>
        /// Removes a ban.
        /// </summary>
        /// <param name="ip">The IP text.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>A task.</returns>
        Task UnbanAsync(string ip, CancellationToken cancellationToken);
    }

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
            BanRecord record = new BanRecord
            {
                Ip = ip,
                Reason = reason,
                Category = category,
                Path = path,
                UserAgent = userAgent,
                CreatedAt = now,
                ExpiresAt = expires
            };
            _bans.AddOrUpdate(
                ip,
                (key, fresh) => fresh,
                (key, existing, fresh) => new BanRecord
                {
                    Ip = fresh.Ip,
                    Reason = fresh.Reason,
                    Category = fresh.Category,
                    Path = fresh.Path,
                    UserAgent = fresh.UserAgent,
                    CreatedAt = existing.CreatedAt,
                    ExpiresAt = existing.ExpiresAt > fresh.ExpiresAt ? existing.ExpiresAt : fresh.ExpiresAt
                },
                record);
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
