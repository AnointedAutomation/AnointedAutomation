// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #836: the DNS record values the resolver abstraction returns.</summary>
    public class DnsRecordTests
    {
        /// <summary>
        /// Proves a TXT record split into character-strings is read as their concatenation, the way RFC 7208, RFC 6376
        /// and RFC 7489 read it.
        /// </summary>
        [Fact]
        public void TxtRecord_JoinsSegments()
        {
            DnsTxtRecord record = new DnsTxtRecord(new List<string> { "v=spf1 ", "include:_spf.example.com ", "~all" });

            Assert.Equal("v=spf1 include:_spf.example.com ~all", record.Text);
            Assert.Equal(3, record.Segments.Count);
            Assert.Equal("include:_spf.example.com ", record.Segments[1]);
        }

        /// <summary>Proves the record copies its segments, so a caller mutating the source list cannot change a result.</summary>
        [Fact]
        public void TxtRecord_CopiesSegments()
        {
            List<string> segments = new List<string> { "v=DMARC1; ", "p=none" };
            DnsTxtRecord record = new DnsTxtRecord(segments);

            segments[0] = "v=DMARC1; p=reject; ";
            segments.Add("rua=mailto:reports@example.com");

            Assert.Equal("v=DMARC1; p=none", record.Text);
            Assert.Equal(2, record.Segments.Count);
        }

        /// <summary>Proves a null segment is rejected instead of being skipped, because skipping would fabricate a record.</summary>
        [Fact]
        public void TxtRecord_NullSegment_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DnsTxtRecord(new List<string> { "v=spf1", null! }));

            Assert.Equal("A TXT record segment must not be null. (Parameter 'segments')", error.Message);
        }

        /// <summary>Proves a null segment list is rejected before the record exists.</summary>
        [Fact]
        public void TxtRecord_NullSegments_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DnsTxtRecord(null!));
        }

        /// <summary>Proves an MX record keeps its preference and exchange host.</summary>
        [Fact]
        public void MxRecord_KeepsFields()
        {
            DnsMxRecord record = new DnsMxRecord(10, "mail.example.com");

            Assert.Equal(10, record.Preference);
            Assert.Equal("mail.example.com", record.Exchange);
        }

        /// <summary>Proves a negative MX preference is rejected instead of being stored as an unusable record.</summary>
        [Fact]
        public void MxRecord_NegativePreference_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DnsMxRecord(-1, "mail.example.com"));

            Assert.Equal("An MX record preference must not be negative. (Parameter 'preference')", error.Message);
        }

        /// <summary>Proves an MX record without an exchange host is rejected.</summary>
        [Fact]
        public void MxRecord_EmptyExchange_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DnsMxRecord(10, " "));

            Assert.Equal("An MX record needs an exchange host. (Parameter 'exchange')", error.Message);
        }
    }
}
