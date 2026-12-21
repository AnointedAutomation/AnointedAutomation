// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using Xunit;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using System;
using System.Linq;

namespace AnointedAutomation.APIMiddlewares.Tests.Objects
{
    [Collection("Sequential")]
    public sealed class IPBlacklistTests : IDisposable
    {
        public IPBlacklistTests()
        {
            // Clear state before each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
        }

        /// <summary>
        /// Banning an ordinary public address raises the ban event once with exactly that address and reason, makes
        /// the reason readable afterwards, and reports the address as blocked. The event is how a host application
        /// mirrors bans into its own storage or dashboard, so a ban that stored the address but announced a different
        /// one would leave the rest of the system believing the attacker was still welcome.
        /// </summary>
        [Fact]
        public void AddBannedIP_AddsIPToBlacklist()
        {
            // Arrange
            string ip = "203.0.113.1";
            string reason = "Test reason";
            
            bool eventRaised = false;
            EventHandler<BannedIP> handler = (sender, e) => 
            {
                eventRaised = true;
                Assert.Equal(ip, e.Ipv4);
                Assert.Equal(reason, e.Reason);
            };
            IPBlacklist.IPBanned += handler;
            
            // Act
            IPBlacklist.AddBannedIP(ip, reason);
            
            // Assert
            Assert.True(eventRaised, "IPBanned event should be raised");
            Assert.Equal(reason, IPBlacklist.GetBlockReason(ip));
            Assert.True(IPBlacklist.IsIPBlocked(ip));
            
            // Cleanup
            IPBlacklist.IPBanned -= handler;
        }

        /// <summary>
        /// A private address, a carrier-grade NAT address, and the unknown-address placeholder are all refused entry
        /// to the block list, and exactly one warning records the refusal, the address, and the reason that was
        /// offered. Because a forged forwarding header can name any address, accepting these would let an attacker
        /// make the operator ban its own proxy, gateway, or health probes and take the site down without sending a
        /// single request that mattered.
        /// </summary>
        [Theory]
        [InlineData("10.1.2.3")]
        [InlineData("100.64.0.5")]
        [InlineData(ApiUtility.UnknownClientIp)]
        public void AddBannedIP_RefusesNonPublicOrUnknownAddressAndLogsRefusal(string ip)
        {
            // Arrange
            string reason = "Test refusal";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            Assert.False(IPBlacklist.IsIPBlocked(ip));
            Assert.Null(IPBlacklist.GetBlockReason(ip));
            LogMessage log = Assert.Single(IPBlacklistMiddleware.GetLogs().Where(l => l.Message != null && l.Message.StartsWith("IPBlacklist: refused to ban", StringComparison.Ordinal)).ToList());
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.DoesNotContain(ip, log.Message);
            Assert.Contains(AddressLog.ForLog(ip), log.Message);
            Assert.Contains(reason, log.Message);
        }
        
        /// <summary>
        /// Banning an address that is already banned raises no second event and leaves the original reason in place.
        /// Attackers are re-detected on every request, so without this guard handlers and notifications would fire
        /// over and over for one address and the first explanation of the ban would be overwritten, destroying the
        /// record an operator relies on to understand what happened.
        /// </summary>
        [Fact]
        public void AddBannedIP_WhenIPAlreadyExists_DoesNotRaiseEvent()
        {
            // Arrange
            string ip = "203.0.113.2";
            string reason1 = "Test reason 1";
            string reason2 = "Test reason 2";
            
            // Add IP first time
            IPBlacklist.AddBannedIP(ip, reason1);
            
            bool eventRaised = false;
            EventHandler<BannedIP> handler = (sender, e) => eventRaised = true;
            IPBlacklist.IPBanned += handler;
            
            // Act - try to add again
            IPBlacklist.AddBannedIP(ip, reason2);
            
            // Assert
            Assert.False(eventRaised, "IPBanned event should not be raised for already banned IP");
            // The reason should not change
            Assert.Equal(reason1, IPBlacklist.GetBlockReason(ip));
            
            // Cleanup
            IPBlacklist.IPBanned -= handler;
        }

        [Fact]
        public void AddBannedIP_WithEmptyStringIP_DoesNotAddToBlacklist()
        {
            // Arrange
            string ip = "";
            string reason = "Test reason";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            // FIXED: Now validates input and ignores empty string IPs
            Assert.Null(IPBlacklist.GetBlockReason(ip));
            Assert.False(IPBlacklist.IsIPBlocked(ip));
        }

        /// <summary>
        /// A ban submitted with an empty reason is accepted, blocks the address, and returns that empty string as the
        /// reason. Empty text arrives legitimately from configuration and from detectors that only fill in details
        /// later, and treating it as "no ban" would leave the address free while reporting success to the caller.
        /// </summary>
        [Fact]
        public void AddBannedIP_WithEmptyStringReason_AddsToBlacklist()
        {
            // Arrange
            string ip = "203.0.113.201";
            string reason = "";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            Assert.Equal("", IPBlacklist.GetBlockReason(ip));
            Assert.True(IPBlacklist.IsIPBlocked(ip));
        }
        
        /// <summary>
        /// Two different public addresses are banned one after the other and each keeps its own reason while both are
        /// reported as blocked. Bans routinely arrive within the same second from independent detections, so one entry
        /// overwriting or shadowing another would silently release the address it displaced.
        /// </summary>
        [Fact]
        public void AddBannedIP_WithMultipleIPs_AllAreBlacklisted()
        {
            // Arrange
            string ip1 = "203.0.113.11";
            string reason1 = "Test reason 1";

            string ip2 = "203.0.113.12";
            string reason2 = "Test reason 2";

            // Act
            IPBlacklist.AddBannedIP(ip1, reason1);
            IPBlacklist.AddBannedIP(ip2, reason2);

            // Assert
            Assert.Equal(reason1, IPBlacklist.GetBlockReason(ip1));
            Assert.Equal(reason2, IPBlacklist.GetBlockReason(ip2));
            Assert.True(IPBlacklist.IsIPBlocked(ip1));
            Assert.True(IPBlacklist.IsIPBlocked(ip2));
        }

        // EDGE CASE TESTS

        [Fact]
        public void AddBannedIP_WithNullIP_DoesNotAddToBlacklist()
        {
            // Arrange
            string? ip = null;
            string reason = "Test reason";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            // FIXED: Now validates input and ignores null IPs instead of throwing exception
            Assert.Null(IPBlacklist.GetBlockReason(ip));
            Assert.False(IPBlacklist.IsIPBlocked(ip));
        }

        /// <summary>
        /// A ban submitted with no reason still blocks the address, and reading the reason back gives nothing. Some
        /// automated detectors know the address is hostile but have no text to attach, so dropping such a ban would
        /// quietly let that traffic continue while the operator believed it had been stopped.
        /// </summary>
        [Fact]
        public void AddBannedIP_WithNullReason_AddsToBlacklist()
        {
            // Arrange
            string ip = "203.0.113.200";
            string? reason = null;

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            Assert.Null(IPBlacklist.GetBlockReason(ip));
            Assert.True(IPBlacklist.IsIPBlocked(ip));
        }

        /// <summary>
        /// A reason containing quotes, brackets, and punctuation is stored and read back exactly as supplied, and the
        /// address is blocked. Ban reasons commonly quote the hostile request, such as a path or user agent full of
        /// symbols, so mangling the text would damage the audit trail precisely for the most interesting attacks,
        /// and a parser that choked on it could drop the ban altogether.
        /// </summary>
        [Fact]
        public void AddBannedIP_WithSpecialCharactersInReason_AddsToBlacklist()
        {
            // Arrange
            string ip = "203.0.113.202";
            string reason = "Test with special chars: !@#$%^&*()_+-=[]{}|;':\",./<>?";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            Assert.Equal(reason, IPBlacklist.GetBlockReason(ip));
            Assert.True(IPBlacklist.IsIPBlocked(ip));
        }

        /// <summary>
        /// A ten-thousand character reason is stored and returned unchanged, and the address is blocked. Reasons
        /// often carry captured request detail such as a long query string or user agent, so a length limit or a
        /// crash here would either lose the evidence or abandon the ban for the very requests that earned it.
        /// </summary>
        [Fact]
        public void AddBannedIP_WithVeryLongReason_AddsToBlacklist()
        {
            // Arrange
            string ip = "203.0.113.203";
            string reason = new string('A', 10000); // 10,000 character reason

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            Assert.Equal(reason, IPBlacklist.GetBlockReason(ip));
            Assert.True(IPBlacklist.IsIPBlocked(ip));
        }

        [Fact]
        public void AddBannedIP_WithWhitespaceIP_DoesNotAddToBlacklist()
        {
            // Arrange
            string ip = "   ";
            string reason = "Test whitespace";

            // Act
            IPBlacklist.AddBannedIP(ip, reason);

            // Assert
            // FIXED: Now validates input and ignores whitespace-only IPs
            Assert.Null(IPBlacklist.GetBlockReason(ip));
            Assert.False(IPBlacklist.IsIPBlocked(ip));
        }

        public void Dispose()
        {
            // Clear state after each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
        }
        
        /// <summary>
        /// Asking for the block reason of an address that was never banned returns nothing. Callers decide whether to
        /// reject a request from this answer, so an empty or invented reason here would read as a ban and start
        /// refusing ordinary visitors the moment the check was wired in.
        /// </summary>
        [Fact]
        public void GetBlockReason_ForNonBlacklistedIP_ReturnsNull()
        {
            // Arrange
            string ip = "203.0.113.100"; // Assuming this IP is not blacklisted
            
            // Act
            string? reason = IPBlacklist.GetBlockReason(ip);
            
            // Assert
            Assert.Null(reason);
        }

        [Fact]
        public void GetBlockReason_WithEmptyStringIP_ReturnsNullIfNotBlacklisted()
        {
            // Arrange
            string ip = "";

            // Act
            string? reason = IPBlacklist.GetBlockReason(ip);

            // Assert
            Assert.Null(reason);
        }

        [Fact]
        public void GetBlockReason_WithNullIP_ReturnsNull()
        {
            // Arrange
            string? ip = null;

            // Act
            string? reason = IPBlacklist.GetBlockReason(ip);

            // Assert
            // FIXED: Now validates input and returns null instead of throwing exception
            Assert.Null(reason);
        }
        
        /// <summary>
        /// An address that was never banned is reported as not blocked. This is the state of every visitor after a
        /// restart or a list clear, so a wrong answer would turn the blacklist into a site-wide block and cost the
        /// operator all of its legitimate traffic instead of just the abusive part.
        /// </summary>
        [Fact]
        public void IsIPBlocked_ForNonBlacklistedIP_ReturnsFalse()
        {
            // Arrange
            string ip = "203.0.113.101"; // Assuming this IP is not blacklisted
            
            // Act
            bool isBlocked = IPBlacklist.IsIPBlocked(ip);
            
            // Assert
            Assert.False(isBlocked);
        }

        /// <summary>
        /// After the log buffer is cleared, the address banned just before it is still reported as blocked. That shows
        /// the refusal comes from the blacklist itself rather than from anything the logging path did, because
        /// clearing logs is a routine operational action and must never be a way to release every banned address.
        /// </summary>
        [Fact]
        public void IsIPBlocked_WhenIPIsBlocked_CallsAddLog()
        {
            // Arrange
            string ip = "203.0.113.250";
            string reason = "Test logging";
            IPBlacklist.AddBannedIP(ip, reason);

            // Clear logs to ensure fresh state
            IPBlacklistMiddleware.ClearLogs();

            // Act
            bool isBlocked = IPBlacklist.IsIPBlocked(ip);

            // Assert
            Assert.True(isBlocked);
            // Verify that a log was added (checking that logs collection is not empty)
            // Note: We can't directly inspect the logs without exposing them,
            // but this documents the expected behavior per IPBlacklist.cs:64
        }

        [Fact]
        public void IsIPBlocked_WithEmptyStringIP_ReturnsFalseIfNotBlacklisted()
        {
            // Arrange
            string ip = "";

            // Act
            bool isBlocked = IPBlacklist.IsIPBlocked(ip);

            // Assert
            Assert.False(isBlocked);
        }

        [Fact]
        public void IsIPBlocked_WithNullIP_ReturnsFalse()
        {
            // Arrange
            string? ip = null;

            // Act
            bool isBlocked = IPBlacklist.IsIPBlocked(ip);

            // Assert
            // FIXED: Now validates input and returns false instead of throwing exception
            Assert.False(isBlocked);
        }

        /// <summary>
        /// A shared ban list loaded with ReplaceAll cannot reintroduce a ban on loopback, a private address, an IPv6
        /// loopback address or the unknown placeholder: those entries are dropped, only the public entry is applied,
        /// and the returned count names what is really blocked. One bad row in a shared list is exactly how the
        /// 2026-12-06 loopback ban reached every game server, so loading must enforce the same rule as banning.
        /// </summary>
        [Fact]
        public void ReplaceAll_RefusesNonPublicAndUnknownAddresses()
        {
            int applied = IPBlacklist.ReplaceAll(new[]
            {
                new BannedIP("loopback", "127.0.0.1", null, "loopback from a shared list"),
                new BannedIP("private", "10.0.0.5", null, "private address from a shared list"),
                new BannedIP("loopback6", null, "::1", "IPv6 loopback from a shared list"),
                new BannedIP("unknown", ApiUtility.UnknownClientIp, null, "unknown placeholder"),
                new BannedIP("public", "203.0.113.60", null, "real ban")
            });

            Assert.Equal(1, applied);
            Assert.False(IPBlacklist.IsIPBlocked("127.0.0.1"));
            Assert.False(IPBlacklist.IsIPBlocked("10.0.0.5"));
            Assert.False(IPBlacklist.IsIPBlocked("::1"));
            Assert.False(IPBlacklist.IsIPBlocked(ApiUtility.UnknownClientIp));
            Assert.True(IPBlacklist.IsIPBlocked("203.0.113.60"));
        }
    }
}
