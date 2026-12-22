// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

using static AnointedAutomation.Deliverability.Tests.Dns.DnsFixtures;

namespace AnointedAutomation.Deliverability.Tests.Dns
{
    /// <summary>
    /// Covers #837: the RFC 1035 parser reads the captured fixtures, joins TXT character-strings, reports NOERROR with
    /// no answer as NODATA, reports NXDOMAIN, and rejects a compression pointer loop, a forward pointer and a name over
    /// 255 octets.
    /// </summary>
    public class DnsMessageTests
    {
        private const ushort TxtType = 16;

        /// <summary>Proves a query carries the name, the type and an EDNS0 record that advertises 4096 bytes.</summary>
        [Fact]
        public void BuildQuery_WithEdns_Advertises4096()
        {
            byte[] query = DnsMessage.BuildQuery(QueryId, "example.com", TxtType, true);

            Assert.Equal(QueryId, (ushort)((query[0] << 8) | query[1]));
            Assert.Equal(0x0100, (query[2] << 8) | query[3]);
            Assert.Equal(1, (query[4] << 8) | query[5]);
            Assert.Equal(1, (query[10] << 8) | query[11]);
            Assert.Equal(4096, (query[query.Length - 8] << 8) | query[query.Length - 7]);
        }

        /// <summary>Proves a response built for another query id is refused, so a late packet cannot answer a query.</summary>
        [Fact]
        public void Parse_ForeignId_Throws()
        {
            byte[] response = Fixture("txt-multi-chunk.bin");

            Assert.Throws<DnsParseException>(() => DnsMessage.Parse(response, 0x4321, "example.com", TxtType));
        }

        /// <summary>Proves a compression pointer that points forward is rejected, because it could loop back.</summary>
        [Fact]
        public void Parse_ForwardPointer_Throws()
        {
            byte[] response = Fixture("forward-pointer.bin");

            Assert.Throws<DnsParseException>(() => DnsMessage.Parse(response, QueryId, "example.com", TxtType));
        }

        /// <summary>Proves a name longer than the 255 octet limit (RFC 1035 section 2.3.4) is rejected.</summary>
        [Fact]
        public void Parse_NameOver255_Throws()
        {
            byte[] response = Fixture("name-over-255.bin");

            Assert.Throws<DnsParseException>(() => DnsMessage.Parse(response, QueryId, "example.com", TxtType));
        }

        /// <summary>Proves a NOERROR response with no answer of the asked type is NODATA, not an empty Ok answer.</summary>
        [Fact]
        public void Parse_NoAnswers_ReturnsNoData()
        {
            byte[] response = Fixture("nodata.bin");

            DnsParsed parsed = DnsMessage.Parse(response, QueryId, "example.com", TxtType);

            Assert.Equal(DnsStatus.NoData, parsed.Status);
            Assert.Empty(parsed.Records);
        }

        /// <summary>Proves a response with RCODE 3 is reported as NXDOMAIN, not as an answer or a failure.</summary>
        [Fact]
        public void Parse_NxDomain_ReturnsNxDomain()
        {
            byte[] response = Fixture("nxdomain.bin");

            DnsParsed parsed = DnsMessage.Parse(response, QueryId, "example.com", TxtType);

            Assert.Equal(DnsStatus.NxDomain, parsed.Status);
            Assert.Empty(parsed.Records);
        }

        /// <summary>
        /// Proves a compression pointer that points at itself is rejected instead of looping forever, which is what a
        /// hostile or broken server would send.
        /// </summary>
        [Fact]
        public void Parse_PointerLoop_Throws()
        {
            byte[] response = Fixture("pointer-loop.bin");

            Assert.Throws<DnsParseException>(() => DnsMessage.Parse(response, QueryId, "example.com", TxtType));
        }

        /// <summary>Proves the truncated bit is read from the header, which is what starts the TCP retry.</summary>
        [Fact]
        public void Parse_TruncatedResponse_ReportsTruncation()
        {
            byte[] response = Fixture("tc-truncated.bin");

            Assert.True(DnsMessage.IsTruncated(response));
            Assert.True(DnsMessage.Matches(response, QueryId, "example.com", TxtType));
        }

        /// <summary>
        /// Proves the two character-strings of one TXT record are joined with no separator (RFC 7208 section 3.3), so a
        /// caller sees the record an SPF or DMARC check expects.
        /// </summary>
        [Fact]
        public void Parse_TxtMultiChunk_JoinsChunks()
        {
            byte[] response = Fixture("txt-multi-chunk.bin");

            DnsParsed parsed = DnsMessage.Parse(response, QueryId, "example.com", TxtType);

            Assert.Equal(DnsStatus.Ok, parsed.Status);
            Assert.Equal("v=spf1 include:_spf.example.com -all", Assert.Single(parsed.Records));
        }

        private static byte[] Fixture(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Dns", "Fixtures", fileName);
            return File.ReadAllBytes(path);
        }
    }
}
