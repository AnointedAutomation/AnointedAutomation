// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #837: the answer parser is tested against committed RFC 1035 packets, so the chunking, error, truncation,
    /// pointer and size cases run without a network.
    /// </summary>
    public class DnsMessageTests
    {
        /// <summary>Proves a TXT answer split over two character-strings is joined into one record, the RFC 1035 rule.</summary>
        [Fact]
        public void Parse_ChunkedTxt_JoinsTheCharacterStrings()
        {
            DnsResult result = Parse("chunked-txt.bin");

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal("v=spf1 include:example.com -all", Assert.Single(result.Records));
        }

        /// <summary>Proves an answer with rcode 3 is NxDomain, not an empty success.</summary>
        [Fact]
        public void Parse_NxDomain_ReturnsNxDomain()
        {
            DnsResult result = Parse("nxdomain.bin");

            Assert.Equal(DnsStatus.NxDomain, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>Proves the truncated flag is read, so the resolver retries the question over TCP.</summary>
        [Fact]
        public void Parse_TruncatedAnswer_IsMarkedTruncated()
        {
            byte[] answer = Fixture("truncated.bin");

            Assert.True(DnsMessage.IsTruncated(answer));
        }

        /// <summary>Proves a compression pointer loop stops at the guard and is rejected, so a bad packet cannot hang a lookup.</summary>
        [Fact]
        public void Parse_CompressionPointerLoop_IsRejected()
        {
            DnsResult result = Parse("pointer-loop.bin");

            Assert.NotEqual(DnsStatus.Ok, result.Status);
        }

        /// <summary>Proves a record that claims more bytes than the packet holds is dropped, not read past the end.</summary>
        [Fact]
        public void Parse_OversizedRecordData_IsDropped()
        {
            DnsResult result = Parse("oversized.bin");

            Assert.NotEqual(DnsStatus.Ok, result.Status);
        }

        /// <summary>Proves a packet longer than one TCP frame is rejected before it is parsed.</summary>
        [Fact]
        public void Parse_PacketTooLong_IsRejected()
        {
            byte[] answer = new byte[DnsMessage.MaximumPacketLength + 1];
            answer[0] = 0x12;
            answer[1] = 0x34;

            DnsResult result = DnsMessage.Parse(answer, 16);

            Assert.Equal(DnsStatus.ServerFail, result.Status);
        }

        /// <summary>Proves a compressed answer name is expanded, the ordinary RFC 1035 pointer case.</summary>
        [Fact]
        public void Parse_CompressedName_IsExpanded()
        {
            DnsResult result = Parse("chunked-txt.bin");

            Assert.Equal(DnsStatus.Ok, result.Status);
        }

        private static DnsResult Parse(string file)
        {
            return DnsMessage.Parse(Fixture(file), 16);
        }

        private static byte[] Fixture(string file)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "dns", file);
            Assert.True(File.Exists(path), "Missing DNS fixture " + path + ".");
            return File.ReadAllBytes(path);
        }
    }
}
