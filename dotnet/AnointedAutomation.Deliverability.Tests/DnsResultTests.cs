// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #836: an answer carries records only when the status is Ok.</summary>
    public class DnsResultTests
    {
        /// <summary>Proves an Ok answer keeps its records, copied so a caller cannot change it.</summary>
        [Fact]
        public void Ok_KeepsAndCopiesRecords()
        {
            List<string> records = new List<string>();
            records.Add("v=spf1 -all");

            DnsResult result = new DnsResult(DnsStatus.Ok, records);
            records.Add("v=spf1 include:_spf.example.com ~all");

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal("v=spf1 -all", Assert.Single(result.Records));
        }

        /// <summary>Proves an Ok answer with no record is rejected instead of reading as a failed lookup.</summary>
        [Fact]
        public void Ok_WithEmptyRecords_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DnsResult(DnsStatus.Ok, new List<string>()));
        }

        /// <summary>Proves a non-Ok answer cannot carry records, so a failure is never reported as an answer.</summary>
        [Fact]
        public void NxDomain_WithRecords_Throws()
        {
            List<string> records = new List<string>();
            records.Add("mail.example.com");

            Assert.Throws<ArgumentException>(() => new DnsResult(DnsStatus.NxDomain, records));
        }

        /// <summary>Proves every non-Ok outcome is a status with no records, not an exception.</summary>
        [Theory]
        [InlineData(DnsStatus.NxDomain)]
        [InlineData(DnsStatus.NoData)]
        [InlineData(DnsStatus.Timeout)]
        [InlineData(DnsStatus.ServerFail)]
        public void NonOkStatus_WithNoRecords_KeepsStatus(DnsStatus status)
        {
            DnsResult result = new DnsResult(status, new List<string>());

            Assert.Equal(status, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>Proves the undetermined status is rejected, so a resolver always reports an outcome.</summary>
        [Fact]
        public void NoneStatus_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DnsResult(DnsStatus.None, new List<string>()));
        }
    }
}
