// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using AnointedAutomation.GrantKit.ProgramData;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #918: each named transform, its default argument and the values it refuses.</summary>
    public class TransformsTests
    {
        /// <summary>Proves sum adds an array of numbers with no floating-point drift.</summary>
        [Fact]
        public void Sum_AddsNumbers()
        {
            string text;
            TransformStatus status = Transforms.Apply("sum", Value("[10, 12.5, 3]"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("25.5", text);
        }

        /// <summary>Proves sum of an empty array is zero, so a program with no months still reports a total.</summary>
        [Fact]
        public void Sum_EmptyArray_Zero()
        {
            string text;
            TransformStatus status = Transforms.Apply("sum", Value("[]"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("0", text);
        }

        /// <summary>Proves sum refuses an array that holds a non-number.</summary>
        [Fact]
        public void Sum_TextItem_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("sum", Value("[1, \"two\"]"), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
            Assert.Equal(string.Empty, text);
        }

        /// <summary>Proves sum refuses a value that is not an array.</summary>
        [Fact]
        public void Sum_NotArray_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("sum", Value("7"), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves count counts the items of an array.</summary>
        [Fact]
        public void Count_CountsItems()
        {
            string text;
            TransformStatus status = Transforms.Apply("count", Value("[30, 40, 50]"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("3", text);
        }

        /// <summary>Proves count refuses a value that is not an array.</summary>
        [Fact]
        public void Count_NotArray_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("count", Value("\"three\""), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves average rounds to two decimals by default.</summary>
        [Fact]
        public void Average_RoundsToDefaultDecimals()
        {
            string text;
            TransformStatus status = Transforms.Apply("average", Value("[1, 2, 2]"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("1.67", text);
        }

        /// <summary>Proves average reads its decimals from the argument.</summary>
        [Fact]
        public void Average_ReadsArgumentDecimals()
        {
            string text;
            Transforms.Apply("average", Value("[1, 2]"), "1", out text);

            Assert.Equal("1.5", text);
        }

        /// <summary>Proves average of an empty array is a type mismatch, because a mean of nothing is undefined.</summary>
        [Fact]
        public void Average_EmptyArray_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("average", Value("[]"), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves percent writes a ratio as a percentage with one decimal by default.</summary>
        [Fact]
        public void Percent_WritesRatio()
        {
            string text;
            TransformStatus status = Transforms.Apply("percent", Value("0.425"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("42.5%", text);
        }

        /// <summary>Proves percent reads its decimals from the argument and rounds half away from zero.</summary>
        [Fact]
        public void Percent_ReadsArgumentDecimals()
        {
            string text;
            Transforms.Apply("percent", Value("0.425"), "0", out text);

            Assert.Equal("43%", text);
        }

        /// <summary>Proves percent refuses a value that is not a number.</summary>
        [Fact]
        public void Percent_Text_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("percent", Value("\"0.4\""), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves join uses ", " when it has no argument.</summary>
        [Fact]
        public void Join_DefaultSeparator()
        {
            string text;
            TransformStatus status = Transforms.Apply("join", Value("[\"a\", \"b\"]"), null, out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("a, b", text);
        }

        /// <summary>Proves join reads its separator from the argument.</summary>
        [Fact]
        public void Join_ReadsArgument()
        {
            string text;
            Transforms.Apply("join", Value("[\"a\", \"b\", \"c\"]"), " and ", out text);

            Assert.Equal("a and b and c", text);
        }

        /// <summary>Proves join refuses an array that holds a non-string.</summary>
        [Fact]
        public void Join_NumberItem_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("join", Value("[1, 2]"), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves date-format writes an ISO 8601 instant as a plain date by default.</summary>
        [Fact]
        public void DateFormat_Default()
        {
            string text;
            TransformStatus status = Transforms.Apply(
                "date-format",
                Value("\"2026-01-15T00:00:00Z\""),
                null,
                out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("2026-01-15", text);
        }

        /// <summary>Proves date-format reads a custom format from the argument.</summary>
        [Fact]
        public void DateFormat_ReadsArgument()
        {
            string text;
            Transforms.Apply("date-format", Value("\"2026-01-15T00:00:00Z\""), "dd/MM/yyyy", out text);

            Assert.Equal("15/01/2026", text);
        }

        /// <summary>Proves date-format refuses text that is not a date.</summary>
        [Fact]
        public void DateFormat_NotADate_TypeMismatch()
        {
            string text;
            TransformStatus status = Transforms.Apply("date-format", Value("\"15 January\""), null, out text);

            Assert.Equal(TransformStatus.TypeMismatch, status);
        }

        /// <summary>Proves round keeps the integer and rounds a half away from zero by default.</summary>
        [Fact]
        public void Round_Default_HalfAwayFromZero()
        {
            string text;
            Transforms.Apply("round", Value("2.5"), null, out text);

            Assert.Equal("3", text);
        }

        /// <summary>Proves round reads its decimals from the argument.</summary>
        [Fact]
        public void Round_ReadsArgumentDecimals()
        {
            string text;
            Transforms.Apply("round", Value("12.3449"), "2", out text);

            Assert.Equal("12.34", text);
        }

        /// <summary>Proves currency writes two decimals, thousands grouped, and the code from the argument.</summary>
        [Fact]
        public void Currency_WritesAmountAndCode()
        {
            string text;
            TransformStatus status = Transforms.Apply("currency", Value("25000.5"), "USD", out text);

            Assert.Equal(TransformStatus.Ok, status);
            Assert.Equal("25,000.50 USD", text);
        }

        /// <summary>Proves currency with no argument writes the amount and no code.</summary>
        [Fact]
        public void Currency_NoCode()
        {
            string text;
            Transforms.Apply("currency", Value("1234.5"), null, out text);

            Assert.Equal("1,234.50", text);
        }

        /// <summary>Proves an unknown transform name is not known, so a template cannot load it.</summary>
        [Fact]
        public void IsKnown_Unknown_False()
        {
            Assert.False(Transforms.IsKnown("total"));
            Assert.True(Transforms.IsKnown("sum"));
        }

        /// <summary>Proves sum and count refuse an argument, because they have nothing to read from one.</summary>
        [Fact]
        public void IsArgumentValid_SumWithArgument_False()
        {
            Assert.False(Transforms.IsArgumentValid("sum", "2"));
            Assert.True(Transforms.IsArgumentValid("sum", null));
        }

        /// <summary>Proves a date format outside the documented tokens is refused.</summary>
        [Fact]
        public void IsArgumentValid_DateFormatToken_False()
        {
            Assert.False(Transforms.IsArgumentValid("date-format", "hh:mm"));
            Assert.True(Transforms.IsArgumentValid("date-format", "yyyy-MM-dd"));
        }

        /// <summary>Proves a decimals argument above six is refused, so rounding stays predictable.</summary>
        [Fact]
        public void IsArgumentValid_TooManyDecimals_False()
        {
            Assert.False(Transforms.IsArgumentValid("round", "7"));
            Assert.True(Transforms.IsArgumentValid("round", "6"));
        }

        /// <summary>Proves a currency code that is not upper-case letters is refused.</summary>
        [Fact]
        public void IsArgumentValid_CurrencyCode_False()
        {
            Assert.False(Transforms.IsArgumentValid("currency", "usd"));
            Assert.True(Transforms.IsArgumentValid("currency", "USD"));
        }

        /// <summary>Proves applying an unknown transform returns Unknown and writes no text.</summary>
        [Fact]
        public void Apply_UnknownName_Unknown()
        {
            string text;
            TransformStatus status = Transforms.Apply("total", Value("1"), null, out text);

            Assert.Equal(TransformStatus.Unknown, status);
            Assert.Equal(string.Empty, text);
        }

        private static JsonElement Value(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.Clone();
        }
    }
}
