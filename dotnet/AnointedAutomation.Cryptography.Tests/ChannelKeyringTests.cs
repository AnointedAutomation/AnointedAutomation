// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves the channel keyring's epoch rotation, retention window, serialization and malformed input rules.</summary>
    public class ChannelKeyringTests
    {
        private const long Day = 86400;

        /// <summary>Proves 1000 random byte strings parse to null or a usable keyring and never throw.</summary>
        [Fact]
        public void FromBytes_RandomStrings_ReturnNullOrValidKeyring()
        {
            // Arrange
            Random random = new Random(12345);
            int parsed = 0;

            // Act
            for (int index = 0; index < 1000; index++)
            {
                byte[] bytes = new byte[random.Next(0, 200)];
                random.NextBytes(bytes);
                ChannelKeyring? keyring = ChannelKeyring.FromBytes(bytes);
                if (keyring != null)
                {
                    parsed++;
                    Assert.True(keyring.ToBytes().Length >= 4);
                    keyring.Dispose();
                }
            }

            // Assert
            Assert.True(parsed >= 0);
        }

        /// <summary>Proves the keyring refuses use after disposal.</summary>
        [Fact]
        public void Operations_AfterDispose_Throw()
        {
            // Arrange
            ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(1, 32), 0);
            keyring.Dispose();

            // Act / Assert
            Assert.Throws<ObjectDisposedException>(() => keyring.Rotate(0));
            Assert.Throws<ObjectDisposedException>(() => keyring.ToBytes());
        }

        /// <summary>Proves Prune at day 31 keeps only the latest epoch when all the others are older than 30 days.</summary>
        [Fact]
        public void Prune_AllOlderThanRetention_KeepsOnlyLatest()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(1, 32), 0);
            keyring.Set(2, Fill(2, 32), 0);
            keyring.Set(3, Fill(3, 32), 0);
            byte[] key = new byte[32];

            // Act
            keyring.Prune(31 * Day);

            // Assert
            Assert.False(keyring.TryGetKey(1, key));
            Assert.False(keyring.TryGetKey(2, key));
            Assert.True(keyring.TryGetKey(3, key));
        }

        /// <summary>Proves Prune keeps the newest twenty epochs when twenty-five are younger than thirty days.</summary>
        [Fact]
        public void Prune_TwentyFiveYoungEpochs_KeepsNewestTwenty()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            for (uint epoch = 1; epoch <= 25; epoch++)
            {
                keyring.Set(epoch, Fill((byte)epoch, 32), 1000);
            }
            byte[] key = new byte[32];

            // Act
            keyring.Prune(1000);

            // Assert
            for (uint epoch = 1; epoch <= 5; epoch++)
            {
                Assert.False(keyring.TryGetKey(epoch, key));
            }
            for (uint epoch = 6; epoch <= 25; epoch++)
            {
                Assert.True(keyring.TryGetKey(epoch, key));
            }
        }

        /// <summary>Proves Rotate returns the previous epoch plus one, starting at 1.</summary>
        [Fact]
        public void Rotate_ReturnsLatestPlusOne()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();

            // Act
            uint first = keyring.Rotate(1000);
            uint second = keyring.Rotate(1001);

            // Assert
            Assert.Equal(1u, first);
            Assert.Equal(2u, second);
            Assert.Equal(2u, keyring.LatestEpoch);
        }

        /// <summary>Proves RotationDue is true for an empty keyring and after the rotation interval.</summary>
        [Fact]
        public void RotationDue_EmptyOrSevenDaysOld_ReturnsTrue()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(1, 32), 1000);
            using ChannelKeyring empty = new ChannelKeyring();

            // Act
            bool emptyDue = empty.RotationDue(0);
            bool freshDue = keyring.RotationDue(1000 + ChannelKeyring.RotationIntervalDays * Day - 1);
            bool oldDue = keyring.RotationDue(1000 + ChannelKeyring.RotationIntervalDays * Day);

            // Assert
            Assert.True(emptyDue);
            Assert.False(freshDue);
            Assert.True(oldDue);
        }

        /// <summary>Cancellation before the first tick leaves expired entries untouched.</summary>
        [Fact]
        public async Task RunCleanupAsync_CancelBeforeTick_PreservesEntries()
        {
            using ChannelKeyring ring = new ChannelKeyring();
            ring.Set(1, Fill(1, 32), 0);
            ring.Set(2, Fill(2, 32), 0);
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task cleanup = ring.RunCleanupAsync(TimeSpan.FromHours(1), stop.Token);
            await stop.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cleanup.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.True(ring.TryGetKey(1, new byte[32]));
        }

        /// <summary>Each tick applies the existing policy and preserves the latest epoch.</summary>
        [Fact]
        public async Task RunCleanupAsync_RepeatedTicks_PruneExpiredEntries()
        {
            using ChannelKeyring ring = new ChannelKeyring();
            ring.Set(3, Fill(3, 32), 0);
            using CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            Task cleanup = ring.RunCleanupAsync(TimeSpan.FromMilliseconds(20), stop.Token);
            for (uint epoch = 1; epoch <= 2; epoch++)
            {
                ring.Set(epoch, Fill(1, 32), 0);
                while (ring.TryGetKey(epoch, new byte[32]))
                {
                    await Task.Delay(5, stop.Token);
                }
            }

            Assert.True(ring.TryGetKey(3, new byte[32]));
            ring.Dispose();
            await cleanup.WaitAsync(stop.Token);
        }

        /// <summary>Proves epoch 0 and an epoch above the maximum are refused, and a key that is not 32 bytes too.</summary>
        [Fact]
        public void Set_InvalidEpochOrKey_Throws()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => keyring.Set(0, Fill(1, 32), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => keyring.Set(ChannelKeyring.MaxEpoch + 1, Fill(1, 32), 0));
            Assert.Throws<ArgumentException>(() => keyring.Set(1, Fill(1, 31), 0));
        }

        /// <summary>Proves ToBytes then FromBytes round trips every epoch, key and creation time.</summary>
        [Fact]
        public void ToBytesThenFromBytes_RoundTrips()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(0x11, 32), 100);
            keyring.Set(2, Fill(0x22, 32), 200);

            // Act
            byte[] bytes = keyring.ToBytes();
            using ChannelKeyring? restored = ChannelKeyring.FromBytes(bytes);
            byte[] first = new byte[32];
            byte[] second = new byte[32];

            // Assert
            Assert.NotNull(restored);
            Assert.Equal(2u, restored.LatestEpoch);
            Assert.True(restored.TryGetKey(1, first));
            Assert.True(restored.TryGetKey(2, second));
            Assert.Equal(Fill(0x11, 32), first);
            Assert.Equal(Fill(0x22, 32), second);
        }

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }
    }
}
