// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.DataQuality.Tests
{

    /// <summary>
    /// Tests for the field checks and their stable codes.
    /// </summary>
    public class FieldCheckTests
    {

        /// <summary>
        /// A decimal range check reports out-of-range for values outside its inclusive bounds and not-a-number
        /// for non-decimal text, and passes bounds and null.
        /// </summary>
        [Fact]
        public void DecimalRangeCheck_CodesAndBounds()
        {
            DecimalRangeCheck check = new DecimalRangeCheck("amount", 0m, 100m);

            Assert.Equal("decimal-range", check.RuleId);
            Assert.Equal("out-of-range", check.Check("-0.01"));
            Assert.Equal("out-of-range", check.Check("100.01"));
            Assert.Equal("not-a-number", check.Check("abc"));
            Assert.Null(check.Check("0"));
            Assert.Null(check.Check("100"));
            Assert.Null(check.Check("50.5"));
            Assert.Null(check.Check(null));
        }

        /// <summary>
        /// Checks reject invalid definitions at construction with the documented exceptions.
        /// </summary>
        [Fact]
        public void FieldChecks_InvalidDefinitions_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new RequiredCheck(null!));
            Assert.Throws<ArgumentNullException>(() => new DecimalRangeCheck(null!, 0m, 1m));
            Assert.Throws<ArgumentException>(() => new DecimalRangeCheck("amount", 2m, 1m));
            Assert.Throws<ArgumentNullException>(() => new RegexCheck(null!, ".*"));
            Assert.Throws<ArgumentNullException>(() => new RegexCheck("email", null!));
            Assert.ThrowsAny<ArgumentException>(() => new RegexCheck("email", "("));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QualityFinding(-1, "field", "rule", "code"));
        }

        /// <summary>
        /// A regex check reports format-mismatch for non-matching text and passes matching text and null.
        /// </summary>
        [Fact]
        public void RegexCheck_FormatMismatchAndPass()
        {
            RegexCheck check = new RegexCheck("email", @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

            Assert.Equal("regex", check.RuleId);
            Assert.Equal(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", check.Pattern);
            Assert.Equal("format-mismatch", check.Check("not-an-email"));
            Assert.Null(check.Check("alice@example.com"));
            Assert.Null(check.Check(null));
        }
        /// <summary>
        /// A required check fails null, empty and whitespace with code missing and passes a present value.
        /// </summary>
        [Fact]
        public void RequiredCheck_NullEmptyWhitespaceFail_PresentPasses()
        {
            RequiredCheck check = new RequiredCheck("name");

            Assert.Equal("required", check.RuleId);
            Assert.Equal("name", check.Field);
            Assert.Equal("missing", check.Check(null));
            Assert.Equal("missing", check.Check(string.Empty));
            Assert.Equal("missing", check.Check("   "));
            Assert.Null(check.Check("Alice"));
        }
    }
}
