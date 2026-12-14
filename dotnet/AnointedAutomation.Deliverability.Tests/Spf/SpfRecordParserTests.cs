// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Deliverability.Spf;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #838: the RFC 7208 section 12 parser behind the SPF check.</summary>
    public class SpfRecordParserTests
    {
        /// <summary>
        /// Proves mechanisms come through in record order with their qualifiers and networks, the redirect is kept
        /// apart from the terms, and exp is a modifier that adds no term.
        /// </summary>
        [Fact]
        public void Parse_MechanismsAndModifiers_KeepsOrder()
        {
            SpfParsed parsed = SpfRecordParser.Parse(
                "v=spf1 ip4:192.0.2.0/24 include:_spf.example.net -all redirect=_spf.example.com exp=explain.example.com");

            Assert.Empty(parsed.SyntaxErrors);
            Assert.Equal(3, parsed.Terms.Count);
            Assert.Equal("ip4", parsed.Terms[0].Name);
            Assert.Equal(24, parsed.Terms[0].PrefixLength);
            Assert.Equal("include", parsed.Terms[1].Name);
            Assert.Equal("_spf.example.net", parsed.Terms[1].Domain);
            Assert.Equal("all", parsed.Terms[2].Name);
            Assert.Equal('-', parsed.Terms[2].Qualifier);
            Assert.Equal("_spf.example.com", parsed.Redirect);
            Assert.False(parsed.HasMacro);
        }

        /// <summary>Proves an unknown mechanism is reported with the whole token, so the mistake is easy to find.</summary>
        [Fact]
        public void Parse_UnknownMechanism_ReportsToken()
        {
            SpfParsed parsed = SpfRecordParser.Parse("v=spf1 foo:bar -all");

            Assert.Single(parsed.SyntaxErrors);
            Assert.Equal("foo:bar", parsed.SyntaxErrors[0]);
        }

        /// <summary>Proves an unknown modifier is ignored (RFC 7208 section 6), so a future modifier is not an error.</summary>
        [Fact]
        public void Parse_UnknownModifier_Ignored()
        {
            SpfParsed parsed = SpfRecordParser.Parse("v=spf1 foo=bar -all");

            Assert.Empty(parsed.SyntaxErrors);
            Assert.Single(parsed.Terms);
        }

        /// <summary>Proves an IPv4 prefix over 32 is a syntax error, so a wrong network never reaches the count.</summary>
        [Fact]
        public void Parse_BadCidr_ReportsToken()
        {
            SpfParsed parsed = SpfRecordParser.Parse("v=spf1 a:example.com/33");

            Assert.Single(parsed.SyntaxErrors);
            Assert.Empty(parsed.Terms);
        }

        /// <summary>Proves a dual CIDR on a and mx is accepted, so the RFC 7208 v4 and v6 lengths both parse.</summary>
        [Fact]
        public void Parse_DualCidr_Accepted()
        {
            SpfParsed parsed = SpfRecordParser.Parse("v=spf1 a/24//64 mx//64 exists:%{ir}.example.com");

            Assert.Empty(parsed.SyntaxErrors);
            Assert.Equal(3, parsed.Terms.Count);
            Assert.True(parsed.HasMacro);
            Assert.True(parsed.Terms[2].HasMacro);
        }

        /// <summary>Proves a broken macro is a syntax error, so a record is never half understood.</summary>
        [Fact]
        public void Parse_BadMacro_ReportsToken()
        {
            SpfParsed parsed = SpfRecordParser.Parse("v=spf1 include:%{d._spf.example.net -all");

            Assert.Single(parsed.SyntaxErrors);
            Assert.Equal("include:%{d._spf.example.net", parsed.SyntaxErrors[0]);
        }

        /// <summary>Proves text that is not an SPF record is refused, so the parser cannot invent terms.</summary>
        [Fact]
        public void Parse_NotSpf_Throws()
        {
            Assert.Throws<ArgumentException>(() => SpfRecordParser.Parse("hello world"));
        }
    }
}
