// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the program data input: JSON text in, and a blank document or a duplicate key refused before a report is
    /// made.
    /// </summary>
    public sealed class ProgramDataTests
    {
        /// <summary>Proves blank JSON is an argument error, because an empty file is a mistake, not empty data.</summary>
        [Fact]
        public void FromJson_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramData.FromJson("  \n "));
        }

        /// <summary>Proves a repeated key inside an array element fails with the repeated key named.</summary>
        [Fact]
        public void FromJson_DuplicateKeyInArrayObject_ThrowsWithPosition()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => ProgramData.FromJson("{ \"items\": [ { \"name\": \"a\", \"name\": \"b\" } ] }"));

            Assert.Equal(1, error.line);
            Assert.Contains("'name'", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a JSON object that repeats a key fails with the line of the repeat.</summary>
        [Fact]
        public void FromJson_DuplicateKey_ThrowsWithPosition()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => ProgramData.FromJson("{ \"a\": 1,\n  \"a\": 2 }"));

            Assert.Equal(2, error.line);
            Assert.Contains("'a'", error.Message, StringComparison.Ordinal);
        }
    }
}
