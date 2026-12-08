// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2026-11-29 00:00:00
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Threading;

namespace AnointedAutomation.APIMiddleware.Objects
{
    /// <summary>
    /// Static, thread-safe class for managing blacklisted IP addresses. A ban either has no end (permanent) or an
    /// expiry; an expired ban never blocks.
    /// </summary>
    public static class IPBlacklist
    {
        private sealed class BanEntry
        {
            internal BanEntry(string? reason, DateTimeOffset? expiresAt)
            {
                Reason = reason;
                ExpiresAt = expiresAt;
            }

            internal string? Reason { get; }

            /// <summary>Null means the ban is permanent.</summary>
            internal DateTimeOffset? ExpiresAt { get; }

            internal bool IsActive(DateTimeOffset now)
            {
                return !ExpiresAt.HasValue || ExpiresAt.Value > now;
            }
        }

        private static ConcurrentDictionary<string, BanEntry> blacklistedIPs = NewMap();

        /// <summary>The clock for ban expiry. Tests replace it; <see cref="ClearBlacklist"/> restores the system clock.</summary>
        internal static TimeProvider Time = TimeProvider.System;

        // Event declaration for when a new IP is added
        /// <summary>
        /// Event triggered when a new IP address is banned, or when an existing ban is lengthened.
        /// <see cref="BannedIP.ExpiresAt"/> is null for a permanent ban.
        /// </summary>
        public static event EventHandler<BannedIP>? IPBanned;

        /// <summary>
        /// Event triggered when an IP address is unbanned by <see cref="RemoveBannedIP"/>.
        /// </summary>
        public static event EventHandler<string>? IPUnbanned;

        private static ConcurrentDictionary<string, BanEntry> NewMap()
        {
            return new ConcurrentDictionary<string, BanEntry>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Adds a permanent ban for an IP address.
        /// </summary>
        /// <param name="ip">The IP address to ban.</param>
        /// <param name="reason">The reason for banning the IP.</param>
        public static void AddBannedIP(string? ip, string? reason)
        {
            Add(ip, reason, null);
        }

        /// <summary>
        /// Adds a ban that ends after <paramref name="duration"/>. Banning an IP that is already banned only
        /// lengthens the ban (a permanent ban is never shortened), and <see cref="IPBanned"/> is raised only when
        /// the ban changed.
        /// </summary>
        /// <param name="ip">The IP address to ban.</param>
        /// <param name="reason">The reason for banning the IP.</param>
        /// <param name="duration">How long the ban lasts. Must be positive.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="duration"/> is not positive.</exception>
        public static void AddBannedIP(string? ip, string? reason, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "A ban duration must be positive.");
            }
            DateTimeOffset now = Time.GetUtcNow();
            DateTimeOffset expiresAt = duration >= DateTimeOffset.MaxValue - now ? DateTimeOffset.MaxValue : now + duration;
            Add(ip, reason, expiresAt);
        }

        private static void Add(string? ip, string? reason, DateTimeOffset? expiresAt)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Warning("Attempted to add null or empty IP to blacklist. Ignoring.")
                );
                return;
            }
            // A non-public address is never a real visitor, and the unknown-address placeholder is not an address to ban.
            if (IsNeverBanned(ip))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Warning("IPBlacklist: refused to ban non-public or unknown address " + ip + ". Reason it would have been banned for: " + reason)
                );
                return;
            }

            DateTimeOffset now = Time.GetUtcNow();
            BanEntry entry = new BanEntry(reason, expiresAt);
            ConcurrentDictionary<string, BanEntry> map = blacklistedIPs;
            while (true)
            {
                BanEntry? existing;
                if (!map.TryGetValue(ip, out existing))
                {
                    if (map.TryAdd(ip, entry))
                    {
                        break;
                    }
                    continue;
                }
                if (existing.IsActive(now) && !Extends(expiresAt, existing.ExpiresAt))
                {
                    return;
                }
                if (map.TryUpdate(ip, entry, existing))
                {
                    break;
                }
            }
            IPBanned?.Invoke(null, new BannedIP(null, ip, null, reason) { ExpiresAt = expiresAt });
        }

        // A non-public address is never a real visitor and the unknown placeholder is not an address: it is refused
        // whichever way a ban arrives, including a shared list loaded with ReplaceAll.
        private static bool IsNeverBanned(string? ip)
        {
            IPAddress? parsed;
            return string.Equals(ip, APIUtility.UnknownClientIp, StringComparison.Ordinal)
                || (IPAddress.TryParse(ip, out parsed) && ClientIpResolver.IsNonPublic(parsed));
        }

        // True when the candidate end is later than the existing one (null = permanent = latest).
        private static bool Extends(DateTimeOffset? candidate, DateTimeOffset? existing)
        {
            if (!existing.HasValue)
            {
                return false;
            }
            if (!candidate.HasValue)
            {
                return true;
            }
            return candidate.Value > existing.Value;
        }

        // Optionally, provide a method to get the block reason for a specific IP
        /// <summary>
        /// Gets the reason why an IP address is blocked.
        /// </summary>
        /// <param name="ipAddress">The IP address to check.</param>
        /// <returns>The reason for blocking the IP, or null if the IP is not blocked (an expired ban counts as not blocked).</returns>
        public static string? GetBlockReason(string? ipAddress)
        {
            BanEntry? entry = GetActive(ipAddress);
            return entry == null ? null : entry.Reason;
        }

        // Check if an IP is blocked and log the reason
        /// <summary>
        /// Checks if an IP address is currently blacklisted. A ban whose expiry has passed does not block and is
        /// dropped on the spot.
        /// </summary>
        /// <param name="ipAddress">The IP address to check.</param>
        /// <returns>True if the IP is blocked, false otherwise.</returns>
        public static bool IsIPBlocked(string? ipAddress)
        {
            BanEntry? entry = GetActive(ipAddress);
            if (entry == null)
            {
                return false;
            }
            IPBlacklistMiddleware.AddLog(LogMessage.Info($"{ipAddress} was already blocked! Reason: {entry.Reason}"));
            return true;
        }

        private static BanEntry? GetActive(string? ipAddress)
        {
            if (string.IsNullOrWhiteSpace(ipAddress))
            {
                return null;
            }
            ConcurrentDictionary<string, BanEntry> map = blacklistedIPs;
            BanEntry? entry;
            if (!map.TryGetValue(ipAddress, out entry))
            {
                return null;
            }
            if (entry.IsActive(Time.GetUtcNow()))
            {
                return entry;
            }
            map.TryRemove(new KeyValuePair<string, BanEntry>(ipAddress, entry));
            return null;
        }

        /// <summary>
        /// Removes an IP address from the blacklist and raises <see cref="IPUnbanned"/>.
        /// </summary>
        /// <param name="ip">The IP address to unban.</param>
        /// <returns>True if the IP was removed, false if it wasn't in the blacklist.</returns>
        public static bool RemoveBannedIP(string? ip)
        {
            if (Remove(ip))
            {
                IPUnbanned?.Invoke(null, ip);
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Informational($"IP {ip} removed from blacklist")
                );
                return true;
            }

            return false;
        }

        /// <summary>
        /// Removes an IP address from the in-memory blacklist immediately and raises no event. Use it when the unban
        /// was already stored elsewhere (for example the database) and only this process needs to forget the ban, so a
        /// persisting <see cref="IPUnbanned"/> subscriber is not called back.
        /// </summary>
        /// <param name="ip">The IP address to remove.</param>
        /// <returns>True if the IP was in the blacklist, false otherwise.</returns>
        public static bool Remove([NotNullWhen(true)] string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                return false;
            }
            BanEntry? removed;
            return blacklistedIPs.TryRemove(ip, out removed);
        }

        /// <summary>
        /// Replaces the whole in-memory blacklist with the given bans in one atomic swap, so readers see the old list
        /// or the new one, never a mix. Meant for a refresher that reloads the authoritative list from a shared store
        /// so a ban or unban made by another instance takes effect here. Bans that are already expired are skipped, and
        /// so are entries for loopback, shared, private, link-local or unspecified addresses and the
        /// <see cref="APIUtility.UnknownClientIp"/> placeholder, so a bad entry in a shared list cannot lock out
        /// localhost. Both <see cref="BannedIP.Ipv4"/> and <see cref="BannedIP.Ipv6"/> are blocked when set, a null
        /// <see cref="BannedIP.ExpiresAt"/> is a permanent ban, and no event is raised.
        /// </summary>
        /// <param name="bans">The complete list of bans that should be in force.</param>
        /// <returns>The number of IP addresses now blocked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the list or one of its entries is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an entry has neither an IPv4 nor an IPv6 address.</exception>
        public static int ReplaceAll(IEnumerable<BannedIP> bans)
        {
            if (bans == null)
            {
                throw new ArgumentNullException(nameof(bans));
            }
            DateTimeOffset now = Time.GetUtcNow();
            ConcurrentDictionary<string, BanEntry> fresh = NewMap();
            foreach (BannedIP ban in bans)
            {
                if (ban == null)
                {
                    throw new ArgumentNullException(nameof(bans), "The ban list contains a null entry.");
                }
                if (string.IsNullOrWhiteSpace(ban.Ipv4) && string.IsNullOrWhiteSpace(ban.Ipv6))
                {
                    throw new ArgumentException($"Ban '{ban._id}' has neither an IPv4 nor an IPv6 address.", nameof(bans));
                }
                BanEntry entry = new BanEntry(ban.Reason, ban.ExpiresAt);
                if (!entry.IsActive(now))
                {
                    continue;
                }
                AddLonger(fresh, ban.Ipv4, entry);
                AddLonger(fresh, ban.Ipv6, entry);
            }
            Interlocked.Exchange(ref blacklistedIPs, fresh);
            return fresh.Count;
        }

        // When one IP appears twice, the ban that lasts longer wins.
        private static void AddLonger(ConcurrentDictionary<string, BanEntry> map, string? ip, BanEntry entry)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                return;
            }
            if (IsNeverBanned(ip))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Warning("IPBlacklist.ReplaceAll: refused to load a ban on non-public or unknown address " + ip + ". Reason: " + entry.Reason)
                );
                return;
            }
            map.AddOrUpdate(ip, entry, (key, existing) => Extends(entry.ExpiresAt, existing.ExpiresAt) ? entry : existing);
        }

        /// <summary>
        /// Drops every ban whose expiry has passed, so IPs that never come back do not stay in memory.
        /// </summary>
        /// <returns>The number of bans dropped.</returns>
        public static int RemoveExpired()
        {
            DateTimeOffset now = Time.GetUtcNow();
            ConcurrentDictionary<string, BanEntry> map = blacklistedIPs;
            int removed = 0;
            foreach (KeyValuePair<string, BanEntry> pair in map)
            {
                if (!pair.Value.IsActive(now) && map.TryRemove(pair))
                {
                    removed++;
                }
            }
            return removed;
        }

        // Method to clear all blacklisted IPs (for testing purposes)
        /// <summary>
        /// Clears all blacklisted IPs and event handlers and restores the system clock (for testing purposes).
        /// </summary>
        public static void ClearBlacklist()
        {
            Interlocked.Exchange(ref blacklistedIPs, NewMap());
            Time = TimeProvider.System;
            // Clear all event handlers
            IPBanned = null;
            IPUnbanned = null;
        }
    }
}
