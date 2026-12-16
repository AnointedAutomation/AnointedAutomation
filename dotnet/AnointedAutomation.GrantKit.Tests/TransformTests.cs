// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Proves the named transforms over the two-program fixture: the six that write a value, the wrong-shape outcomes
    /// that a mapper reports as findings, and the load-time refusal of an unknown name or a bad argument.
    /// </summary>
    public sealed class TransformTests
    {
        /// <summary>Proves the participants of both programs add up to 65.</summary>
        [Fact]
        public void Sum_Participants_Is65()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[*].participants", "sum");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("65", outcome.Text);
        }

        /// <summary>Proves count writes how many programs the data holds, not what they contain.</summary>
        [Fact]
        public void Count_Programs_Is2()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[*]", "count");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("2", outcome.Text);
        }

        /// <summary>Proves the average budget keeps every decimal place, so money is never rounded by accident.</summary>
        [Fact]
        public void Average_Budget_IsExactDecimal()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[*].budget", "average");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("10000.375", outcome.Text);
        }

        /// <summary>Proves a percent divides one program's participants by all of them and rounds to one decimal.</summary>
        [Fact]
        public void Percent_YouthOfAll_Is61_5()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(
                document,
                "programs[name=Youth].participants",
                "percent:programs[*].participants");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("61.5", outcome.Text);
        }

        /// <summary>Proves join writes the string forms with the separator the template names.</summary>
        [Fact]
        public void Join_Names_WithSeparator()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[*].name", "join:, ");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("Youth, Seniors", outcome.Text);
        }

        /// <summary>Proves an ISO date is parsed and written with the .NET format the template names, invariant.</summary>
        [Fact]
        public void DateFormat_Iso_Formats()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[0].startDate", "date-format:dd MMMM yyyy");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("01 January 2026", outcome.Text);
        }

        /// <summary>Proves round keeps the number of decimals the template names and rounds a midpoint away from zero.</summary>
        [Fact]
        public void Round_2_AwayFromZero()
        {
            using JsonDocument document = JsonDocument.Parse("{ \"value\": 2.345 }");

            TransformOutcome outcome = Run(document, "value", "round:2");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("2.35", outcome.Text);
        }

        /// <summary>Proves currency writes two decimals with a thousands separator, then the ISO code.</summary>
        [Fact]
        public void Currency_Usd_Formats()
        {
            using JsonDocument document = JsonDocument.Parse("{ \"value\": 20000.75 }");

            TransformOutcome outcome = Run(document, "value", "currency:USD");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("20,000.75 USD", outcome.Text);
        }

        /// <summary>Proves adding text is a type mismatch with a message, not a wrong number.</summary>
        [Fact]
        public void Sum_OnText_TypeMismatch()
        {
            using JsonDocument document = JsonDocument.Parse("{ \"value\": \"many\" }");

            TransformOutcome outcome = Run(document, "value", "sum");

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
            Assert.Null(outcome.Text);
            Assert.False(string.IsNullOrWhiteSpace(outcome.Message));
        }

        /// <summary>Proves round refuses two values, because a single number cannot stand for both.</summary>
        [Fact]
        public void Round_OnTwoValues_TypeMismatch()
        {
            using JsonDocument document = Fixture();

            TransformOutcome outcome = Run(document, "programs[*].participants", "round:0");

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
            Assert.Contains("2", outcome.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an average of no values is no value, so the report leaves the field empty.</summary>
        [Fact]
        public void Average_NoValues_NoValue()
        {
            using JsonDocument document = Fixture();
            List<JsonElement> values = new List<JsonElement>();

            TransformOutcome outcome = TransformRegistry.Apply(
                TransformRegistry.Parse("average"),
                values,
                document.RootElement);

            Assert.Equal(TransformStatus.NoValue, outcome.status);
            Assert.Null(outcome.Text);
        }

        /// <summary>Proves a percent over a denominator of zero is no value, never a division error.</summary>
        [Fact]
        public void Percent_ZeroDenominator_NoValue()
        {
            using JsonDocument document = JsonDocument.Parse(
                "{ \"programs\": [ { \"name\": \"Youth\", \"participants\": 40 } ], \"total\": 0 }");

            TransformOutcome outcome = Run(document, "programs[*].participants", "percent:total");

            Assert.Equal(TransformStatus.NoValue, outcome.status);
            Assert.Null(outcome.Text);
        }

        /// <summary>Proves a name the kit does not know fails at load, so a typo never reaches a report.</summary>
        [Fact]
        public void Parse_Unknown_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("shout"));
        }

        /// <summary>Proves round without its digit count fails at load, because the count has no default.</summary>
        [Fact]
        public void Parse_RoundWithoutArg_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("round"));
        }

        /// <summary>Proves a currency code must be three upper-case letters, so 'usd' fails at load.</summary>
        [Fact]
        public void Parse_CurrencyLowercase_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("currency:usd"));
        }

        private static TransformOutcome Run(JsonDocument document, string path, string transform)
        {
            PathResult result = PathResolver.Resolve(DataPath.Parse(path), document.RootElement);
            return TransformRegistry.Apply(
                TransformRegistry.Parse(transform),
                result.Values,
                document.RootElement);
        }

        private static JsonDocument Fixture()
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "program-data",
                "two-programs.json");
            return JsonDocument.Parse(File.ReadAllText(path));
        }
    }
}
