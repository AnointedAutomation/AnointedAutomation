// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Proves the named transforms over the two-program fixture: each one writes a value, the wrong-shape outcomes
    /// that a mapper reports as findings, and the load-time refusal of an unknown name or a bad argument.
    /// </summary>
    public sealed class TransformTests
    {
        /// <summary>Proves sum adds both programs' participants to 65 with no floating-point drift.</summary>
        [Fact]
        public void Sum_Participants_Is65()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "sum", "programs[*].participants");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("65", outcome.Text);
        }

        /// <summary>Proves count counts the programs of the fixture.</summary>
        [Fact]
        public void Count_Programs_Is2()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "count", "programs");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("2", outcome.Text);
        }

        /// <summary>Proves average of the two budgets is the exact decimal mean, not a rounded one.</summary>
        [Fact]
        public void Average_Budget_IsExactDecimal()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "average", "programs[*].budget");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("10000.375", outcome.Text);
        }

        /// <summary>Proves percent divides the youth participants by every participant and rounds to one decimal.</summary>
        [Fact]
        public void Percent_YouthOfAll_Is61_5()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "percent:programs[*].participants", "programs[name=Youth].participants");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("61.5", outcome.Text);
        }

        /// <summary>Proves join connects the program names with its separator.</summary>
        [Fact]
        public void Join_Names_WithSeparator()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "join: and ", "programs[*].name");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("Youth and Seniors", outcome.Text);
        }

        /// <summary>Proves date-format reads an ISO date and writes the requested format.</summary>
        [Fact]
        public void DateFormat_Iso_Formats()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "date-format:dd/MM/yyyy", "programs[name=Youth].startDate");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("01/01/2026", outcome.Text);
        }

        /// <summary>Proves round keeps two decimals and rounds a half away from zero.</summary>
        [Fact]
        public void Round_2_AwayFromZero()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            JsonDocument value = JsonDocument.Parse("12.345");
            TransformOutcome outcome = TransformRegistry.Apply(
                TransformRegistry.Parse("round:2"),
                new List<JsonElement> { value.RootElement.Clone() },
                data.RootElement);

            Assert.Equal("12.35", outcome.Text);
            value.Dispose();
        }

        /// <summary>Proves currency writes one amount grouped with two decimals and the code.</summary>
        [Fact]
        public void Currency_Usd_Formats()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "currency:USD", "programs[name=Youth].budget");

            Assert.Equal(TransformStatus.Value, outcome.status);
            Assert.Equal("12,000.50 USD", outcome.Text);
        }

        /// <summary>Proves currency on several values is a type mismatch, because it reads one amount.</summary>
        [Fact]
        public void Currency_OnTwoValues_TypeMismatch()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "currency:USD", "programs[*].budget");

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
        }

        /// <summary>Proves sum on text is a type mismatch, never an exception.</summary>
        [Fact]
        public void Sum_OnText_TypeMismatch()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "sum", "programs[*].name");

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
            Assert.Null(outcome.Text);
            Assert.NotNull(outcome.Message);
        }

        /// <summary>Proves round on two values is a type mismatch, because it reads one value.</summary>
        [Fact]
        public void Round_OnTwoValues_TypeMismatch()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = Apply(data, "round:0", "programs[*].participants");

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
        }

        /// <summary>Proves average of no values has no value to write.</summary>
        [Fact]
        public void Average_NoValues_NoValue()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            TransformOutcome outcome = TransformRegistry.Apply(
                TransformRegistry.Parse("average"),
                new List<JsonElement>(),
                data.RootElement);

            Assert.Equal(TransformStatus.NoValue, outcome.status);
            Assert.Null(outcome.Text);
        }

        /// <summary>Proves percent with a denominator of zero has no value to write.</summary>
        [Fact]
        public void Percent_ZeroDenominator_NoValue()
        {
            using JsonDocument data = JsonDocument.Parse("{\"zero\": [0, 0], \"part\": [1]}");

            TransformOutcome outcome = TransformRegistry.Apply(
                TransformRegistry.Parse("percent:zero[*]"),
                Values(data, "part"),
                data.RootElement);

            Assert.Equal(TransformStatus.NoValue, outcome.status);
        }

        /// <summary>Proves an unknown transform is refused when the template is built.</summary>
        [Fact]
        public void Parse_Unknown_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("total"));

            Assert.Contains("total", error.Message);
        }

        /// <summary>Proves round without its argument is refused when the template is built.</summary>
        [Fact]
        public void Parse_RoundWithoutArg_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("round"));
        }

        /// <summary>Proves a currency code that is not three upper-case letters is refused at load.</summary>
        [Fact]
        public void Parse_CurrencyLowercase_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("currency:usd"));
        }

        /// <summary>Proves an argument on a transform that takes none is refused at load.</summary>
        [Fact]
        public void Parse_SumWithArgument_Throws()
        {
            Assert.Throws<ArgumentException>(() => TransformRegistry.Parse("sum:2"));
        }

        /// <summary>Proves date-format refuses text that is not an ISO date, as a finding and not an exception.</summary>
        [Fact]
        public void DateFormat_NotIso_TypeMismatch()
        {
            using JsonDocument data = JsonDocument.Parse("{\"when\": \"15 January\"}");

            TransformOutcome outcome = TransformRegistry.Apply(
                TransformRegistry.Parse("date-format:yyyy-MM-dd"),
                Values(data, "when"),
                data.RootElement);

            Assert.Equal(TransformStatus.TypeMismatch, outcome.status);
        }

        /// <summary>Proves IsKnown names the transforms and refuses anything else.</summary>
        [Fact]
        public void IsKnown_NamesTheTransforms()
        {
            Assert.True(TransformRegistry.IsKnown("sum"));
            Assert.False(TransformRegistry.IsKnown("total"));
        }

        private static TransformOutcome Apply(JsonDocument data, string transform, string path)
        {
            PathResult resolved = PathResolver.Resolve(DataPath.Parse(path), data.RootElement);
            return TransformRegistry.Apply(TransformRegistry.Parse(transform), resolved.Values, data.RootElement);
        }

        private static List<JsonElement> Values(JsonDocument data, string property)
        {
            List<JsonElement> values = new List<JsonElement>();
            values.Add(data.RootElement.GetProperty(property).Clone());
            if (data.RootElement.GetProperty(property).ValueKind == JsonValueKind.Array)
            {
                values.Clear();
                foreach (JsonElement item in data.RootElement.GetProperty(property).EnumerateArray())
                {
                    values.Add(item.Clone());
                }
            }
            return values;
        }
    }
}
