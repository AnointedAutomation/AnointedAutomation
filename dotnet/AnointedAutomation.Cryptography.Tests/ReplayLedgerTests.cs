// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Cryptography;
using Xunit;

using static AnointedAutomation.Cryptography.Tests.ChannelTestTime;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves the replay ledger's capacity, 30 day expiry, thread safety and serialization.</summary>
    public class ReplayLedgerTests
    {

        /// <summary>Proves an entry claimed at t is refused at t plus 30 days and accepted one second later.</summary>
        [Fact]
        public void Claim_AfterExpiry_IsRefusedUntilExpiryPasses()
        {
            // Arrange
            ReplayLedger ledger = new ReplayLedger();
            byte[] messageId = MessageId(7);
            Assert.True(ledger.Claim("channel", "user", "device", messageId, 0));

            // Act
            bool atExpiry = ledger.Claim("channel", "user", "device", messageId, ReplayLedger.ExpireDays * Day);
            bool afterExpiry = ledger.Claim("channel", "user", "device", messageId, (ReplayLedger.ExpireDays * Day) + 1);

            // Assert
            Assert.False(atExpiry);
            Assert.True(afterExpiry);
        }

        /// <summary>Proves eight threads claiming the same message exactly once succeed exactly once.</summary>
        [Fact]
        public void Claim_EightThreadsSameMessage_SucceedsExactlyOnce()
        {
            // Arrange
            ReplayLedger ledger = new ReplayLedger();
            byte[] messageId = MessageId(9);
            int successes = 0;

            // Act
            Parallel.For(0, 8, _ =>
            {
                for (int attempt = 0; attempt < 125; attempt++)
                {
                    if (ledger.Claim("channel", "user", "device", messageId, 1000))
                    {
                        Interlocked.Increment(ref successes);
                    }
                }
            });

            // Assert
            Assert.Equal(1, successes);
        }

        /// <summary>Proves 100,001 distinct claims leave exactly 100,000 entries and the evicted first id is claimable again.</summary>
        [Fact]
        public void Claim_HundredThousandAndOneDistinct_KeepsCapacityAndAllowsTheEvictedFirst()
        {
            // Arrange
            ReplayLedger ledger = new ReplayLedger();

            // Act
            for (uint index = 0; index <= 100000; index++)
            {
                Assert.True(ledger.Claim("channel", "user", "device", MessageId(index), 1000));
            }
            bool firstAgain = ledger.Claim("channel", "user", "device", MessageId(0), 1000);

            // Assert
            Assert.Equal(ReplayLedger.Capacity, ledger.Count);
            Assert.True(firstAgain);
        }

        /// <summary>Proves a message id that is not 16 bytes is refused instead of throwing.</summary>
        [Fact]
        public void Claim_ShortMessageId_ReturnsFalse()
        {
            // Arrange
            ReplayLedger ledger = new ReplayLedger();

            // Act
            bool claimed = ledger.Claim("channel", "user", "device", new byte[15], 0);

            // Assert
            Assert.False(claimed);
            Assert.Equal(0, ledger.Count);
        }

        /// <summary>Proves 1000 random byte strings parse to null or a usable ledger and never throw.</summary>
        [Fact]
        public void FromBytes_RandomStrings_ReturnNullOrValidLedger()
        {
            // Arrange
            Random random = new Random(12345);

            // Act
            for (int index = 0; index < 1000; index++)
            {
                byte[] bytes = new byte[random.Next(0, 200)];
                random.NextBytes(bytes);
                ReplayLedger? ledger = ReplayLedger.FromBytes(bytes);
                if (ledger != null)
                {
                    Assert.True(ledger.ToBytes().Length >= 4);
                }
            }

            // Assert
            Assert.True(true);
        }

        /// <summary>Proves ToBytes then FromBytes keeps every claim, so a restart cannot replay an old message.</summary>
        [Fact]
        public void ToBytesThenFromBytes_KeepsClaims()
        {
            // Arrange
            ReplayLedger ledger = new ReplayLedger();
            byte[] first = MessageId(1);
            byte[] second = MessageId(2);
            Assert.True(ledger.Claim("channel", "user", "device", first, 10));
            Assert.True(ledger.Claim("channel", "user2", "device2", second, 20));

            // Act
            byte[] bytes = ledger.ToBytes();
            ReplayLedger? restored = ReplayLedger.FromBytes(bytes);

            // Assert
            Assert.NotNull(restored);
            Assert.Equal(2, restored.Count);
            Assert.False(restored.Claim("channel", "user", "device", first, 10));
            Assert.False(restored.Claim("channel", "user2", "device2", second, 10));
        }

        private static byte[] MessageId(uint value)
        {
            byte[] messageId = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(messageId, value);
            return messageId;
        }
    }
}
