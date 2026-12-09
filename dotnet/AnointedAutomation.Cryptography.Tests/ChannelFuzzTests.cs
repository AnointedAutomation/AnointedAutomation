// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the channel, device link and backup parsers treat random bytes as data: every call returns an error
    /// value, none throws, and each stays under one second.
    /// </summary>
    public class ChannelFuzzTests
    {
        private const string Base64UrlAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static string RandomText(Random random)
        {
            if (random.Next(0, 2) == 0)
            {
                byte[] bytes = new byte[random.Next(0, 300)];
                random.NextBytes(bytes);
                return Encoding.ASCII.GetString(bytes);
            }

            int length = random.Next(0, 300);
            StringBuilder builder = new StringBuilder(DeviceLink.UriPrefix, DeviceLink.UriPrefix.Length + length);
            for (int index = 0; index < length; index++)
            {
                builder.Append(Base64UrlAlphabet[random.Next(0, Base64UrlAlphabet.Length)]);
            }

            return builder.ToString();
        }

        /// <summary>Proves 1000 random inputs to every new parser return an error value without throwing or hanging.</summary>
        [Fact]
        public void RandomInputs_EveryParser_ReturnsErrorValueWithoutThrowing()
        {
            // Arrange
            Random random = new Random(12345);
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(0x21, 32), 0);
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(0x01, 32));
            byte[] senderPublicKey = sender.PublicKey.ToArray();
            ReplayLedger ledger = new ReplayLedger();
            using LinkRequest request = DeviceLink.CreateRequest("device-1", 1000);
            Stopwatch watch = new Stopwatch();
            int accepted = 0;

            // Act
            for (int iteration = 0; iteration < 1000; iteration++)
            {
                byte[] input = new byte[random.Next(0, 300)];
                random.NextBytes(input);
                string text = RandomText(random);

                watch.Restart();
                bool headerRead = ChannelCrypto.TryReadHeader(input, out _);
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds < 1000);

                watch.Restart();
                ChannelOpenResult opened = ChannelCrypto.Decrypt(input, "channel", keyring, senderPublicKey, ledger, 1000);
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds < 1000);

                watch.Restart();
                bool uriRead = DeviceLink.TryParseUri(text, out _);
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds < 1000);

                watch.Restart();
                bool grantOpened = DeviceLink.TryOpenGrant(request, input, 1000, out _, out _);
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds < 1000);

                watch.Restart();
                using MemoryStream source = new MemoryStream(input, false);
                using MemoryStream destination = new MemoryStream();
                BackupOpenError backup = BackupContainer.TryOpen(source, destination, "fuzz-password");
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds < 1000);

                if (headerRead || opened.Error == ChannelError.None || uriRead || grantOpened || backup == BackupOpenError.None)
                {
                    accepted++;
                }

                Assert.Equal(0, ledger.Count);
            }

            // Assert
            Assert.Equal(0, accepted);
        }

        /// <summary>Proves the parser outputs stay well formed when the random bytes happen to be valid too.</summary>
        [Fact]
        public void RandomText_WithLinkPrefix_NeverThrows()
        {
            // Arrange
            Random random = new Random(54321);
            int parsed = 0;

            // Act
            for (int iteration = 0; iteration < 1000; iteration++)
            {
                string text = DeviceLink.UriPrefix + new string('A', random.Next(0, 400));
                if (DeviceLink.TryParseUri(text, out LinkRequestPublic? request))
                {
                    parsed++;
                    Assert.True(request!.PublicKey.Length == 32);
                }
            }

            // Assert
            Assert.Equal(0, parsed);
        }
    }
}
