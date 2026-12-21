// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    public class FrankedContentTests
    {
        [Fact]
        public void CopiesRemainIndependentAndJsonRoundTrips()
        {
            byte[] content = new byte[33];
            byte[] commitment = new byte[32];
            content[0] = 1;
            commitment[0] = 2;
            FrankedContent original = new FrankedContent(content, commitment);
            string expected = JsonSerializer.Serialize(new { Content = content, Commitment = commitment });

            content[0] = 3;
            commitment[0] = 4;
            original.CopyContent()[0] = 5;
            original.CopyCommitment()[0] = 6;

            string encoded = JsonSerializer.Serialize(original);
            Assert.Equal(expected, encoded);
            FrankedContent decoded = Assert.IsType<FrankedContent>(JsonSerializer.Deserialize<FrankedContent>(encoded));
            Assert.Equal(original.CopyContent(), decoded.CopyContent());
            Assert.Equal(original.CopyCommitment(), decoded.CopyCommitment());
        }

        [Fact]
        public void DeviceLinkKeepsThePublishedPrefix()
        {
            Assert.Equal("anointedchat://link/", DeviceLink.UriPrefix);
        }
    }
}
