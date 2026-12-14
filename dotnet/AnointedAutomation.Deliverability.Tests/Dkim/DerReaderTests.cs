// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Deliverability.Dkim;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #839: the hand-written DER reader agrees with OpenSSL and rejects broken bytes.</summary>
    public class DerReaderTests
    {
        /// <summary>
        /// Proves the committed keys read as the bit counts OpenSSL printed for them: 2048, 1024 and 512, so the
        /// parser cannot silently report a stronger key than the record holds.
        /// </summary>
        [Fact]
        public void Modulus_MatchesOpenSsl()
        {
            Assert.Equal(2048, DerReader.ReadRsaModulusBits(Convert.FromBase64String(DkimFixtures.Rsa2048)));
            Assert.Equal(1024, DerReader.ReadRsaModulusBits(Convert.FromBase64String(DkimFixtures.Rsa1024)));
            Assert.Equal(512, DerReader.ReadRsaModulusBits(Convert.FromBase64String(DkimFixtures.Rsa512)));
        }

        /// <summary>Proves a key cut short of its last bytes returns null instead of a bit count.</summary>
        [Fact]
        public void Truncated_ReturnsNull()
        {
            byte[] key = Convert.FromBase64String(DkimFixtures.Rsa2048);
            byte[] truncated = new byte[key.Length - 10];
            Array.Copy(key, truncated, truncated.Length);

            Assert.Null(DerReader.ReadRsaModulusBits(truncated));
        }

        /// <summary>Proves bytes that are not DER at all return null, so a bad p= becomes a finding.</summary>
        [Fact]
        public void NotDer_ReturnsNull()
        {
            Assert.Null(DerReader.ReadRsaModulusBits(new byte[] { 0xFF, 0x01, 0x02 }));
            Assert.Null(DerReader.ReadRsaModulusBits(Array.Empty<byte>()));
        }
    }
}
