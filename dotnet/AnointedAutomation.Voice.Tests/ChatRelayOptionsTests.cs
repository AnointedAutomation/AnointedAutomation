// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Proves the relay refuses unsafe or incomplete configuration at construction.</summary>
    public sealed class ChatRelayOptionsTests
    {
        private static ChatRelayOptions Defaults()
        {
            ChatRelayOptions options = new ChatRelayOptions();
            options.Port = 0;
            options.FrankingServerKey = new byte[32];
            return options;
        }

        /// <summary>Proves a complete default configuration validates.</summary>
        [Fact]
        public void Validate_DefaultsWithPortAndKey_DoesNotThrow()
        {
            // Arrange
            ChatRelayOptions options = Defaults();

            // Act
            Exception? error = Record.Exception(() => options.Validate());

            // Assert
            Assert.Null(error);
        }

        /// <summary>Proves the relay cannot start without a 32 byte franking server key.</summary>
        [Fact]
        public void Validate_MissingFrankingKey_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.FrankingServerKey = Array.Empty<byte>();

            // Act / Assert
            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        /// <summary>Proves a franking key of the wrong length is rejected.</summary>
        [Fact]
        public void Validate_TwentyByteFrankingKey_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.FrankingServerKey = new byte[20];

            // Act / Assert
            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        /// <summary>Proves a non-positive pre-auth timeout is rejected.</summary>
        [Fact]
        public void Validate_ZeroPreAuthTimeout_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.PreAuthTimeout = TimeSpan.Zero;

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves a non-positive queue lifetime is rejected.</summary>
        [Fact]
        public void Validate_NegativeQueueTimeToLive_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.QueueTimeToLive = TimeSpan.FromDays(-1);

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves a zero send rate is rejected.</summary>
        [Fact]
        public void Validate_ZeroSendsPerSecond_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.SendsPerSecond = 0;

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves an out-of-range port is rejected.</summary>
        [Fact]
        public void Validate_PortAboveSixteenBits_Throws()
        {
            // Arrange
            ChatRelayOptions options = Defaults();
            options.Port = 70000;

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }
    }
}
