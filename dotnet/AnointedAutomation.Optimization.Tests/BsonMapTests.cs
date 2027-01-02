// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
// Ported from the API repo's NUnit suite to xUnit. Since #798 these tests also pin the Repository.Mongo
// behaviour that won the merge (range-checked narrowing, no "BsonNull" text, exact integral rendering).

using System;
using AnointedAutomation.Optimization;
using AnointedAutomation.Logging;
using MongoDB.Bson;
using Xunit;

namespace AnointedAutomation.Optimization.Tests
{
    public partial class BsonMapTests
    {

        /// <summary>
        /// Proves the BsonValue accessors coerce like their document counterparts, truncating doubles, parsing numeric
        /// strings and rejecting non-boolean or non-date values.
        /// </summary>
        [Fact]
        public void BsonValueOverloads_CoerceLikeTheirDocumentCounterparts()
        {
            Assert.Equal("hi", ((BsonValue?)new BsonString("hi")).AsStringOrNull());
            Assert.Equal("7", ((BsonValue?)new BsonInt32(7)).AsStringOrNull());
            Assert.Null(((BsonValue?)null).AsStringOrNull());

            Assert.Equal(9L, ((BsonValue?)new BsonInt64(9L)).AsInt64Or());
            Assert.Equal(3L, ((BsonValue?)new BsonDouble(3.9)).AsInt64Or());
            Assert.Equal(42L, ((BsonValue?)new BsonString("42")).AsInt64Or());
            Assert.Equal(-1L, ((BsonValue?)new BsonString("x")).AsInt64Or(-1));
            Assert.Equal(0L, ((BsonValue?)null).AsInt64Or());

            Assert.True(((BsonValue?)new BsonBoolean(true)).AsBooleanOr());
            Assert.False(((BsonValue?)new BsonString("true")).AsBooleanOr());
            Assert.True(((BsonValue?)null).AsBooleanOr(true));

            DateTime when = new DateTime(2026, 7, 30, 0, 0, 0, DateTimeKind.Utc);
            Assert.Equal(when, ((BsonValue?)new BsonDateTime(when)).AsNullableUtcDateTime());
            Assert.Null(((BsonValue?)new BsonString("nope")).AsNullableUtcDateTime());
            Assert.Null(((BsonValue?)null).AsNullableUtcDateTime());
        }

        /// <summary>
        /// Proves the date readers return a BSON date as UTC and fall back (or null) for a missing or non-date value.
        /// </summary>
        [Fact]
        public void DateGetters_ReadOrFallBack()
        {
            BsonDocument doc = Sample();
            DateTime expected = new DateTime(2026, 7, 30, 0, 0, 0, DateTimeKind.Utc);
            Assert.Equal(expected, doc.GetDateTimeOr("when", DateTime.MinValue));
            Assert.Equal(expected, doc.GetNullableDateTime("when"));
            Assert.Null(doc.GetNullableDateTime("absent"));
            Assert.Equal(DateTime.MinValue, doc.GetDateTimeOr("name", DateTime.MinValue));
        }

        /// <summary>
        /// Proves GetBoolCoercedOrNull accepts a boolean or the strings "true"/"false" and returns null for any other
        /// value or a missing key.
        /// </summary>
        [Fact]
        public void GetBoolCoercedOrNull_BoolOrStringOrNull()
        {
            Assert.True(new BsonDocument { { "b", true } }.GetBoolCoercedOrNull("b"));
            Assert.True(new BsonDocument { { "b", "true" } }.GetBoolCoercedOrNull("b"));
            Assert.False(new BsonDocument { { "b", "false" } }.GetBoolCoercedOrNull("b"));
            Assert.Null(new BsonDocument { { "b", "maybe" } }.GetBoolCoercedOrNull("b"));
            Assert.Null(new BsonDocument().GetBoolCoercedOrNull("b"));
        }

        /// <summary>
        /// Proves GetBoolOr accepts only a BSON boolean and returns the fallback for a missing or string value.
        /// </summary>
        [Fact]
        public void GetBoolOr_ReadsOrFallsBack()
        {
            BsonDocument doc = Sample();
            Assert.True(doc.GetBoolOr("active"));
            Assert.True(doc.GetBoolOr("absent", true));
            Assert.False(doc.GetBoolOr("name", false));
        }

        /// <summary>
        /// Proves GetDoubleCoercedOrNull returns a nullable double for a number or numeric string and null for a bad
        /// string, BsonNull or a missing key.
        /// </summary>
        [Fact]
        public void GetDoubleCoercedOrNull_NumericStringOrNull()
        {
            Assert.Equal(5.0, new BsonDocument { { "a", 5 } }.GetDoubleCoercedOrNull("a"));
            Assert.Equal(6.25, new BsonDocument { { "a", "6.25" } }.GetDoubleCoercedOrNull("a"));
            Assert.Null(new BsonDocument { { "a", "bad" } }.GetDoubleCoercedOrNull("a"));
            Assert.Null(new BsonDocument { { "a", BsonNull.Value } }.GetDoubleCoercedOrNull("a"));
            Assert.Null(new BsonDocument().GetDoubleCoercedOrNull("a"));
        }

        /// <summary>
        /// Proves GetDoubleCoercedOr reads a numeric or numeric-string value under the primary or fallback key and
        /// falls back when the value is missing, null or unparseable.
        /// </summary>
        [Fact]
        public void GetDoubleCoercedOr_PascalCamel_NumericOrString()
        {
            Assert.Equal(12.5, new BsonDocument { { "Price", 12.5 } }.GetDoubleCoercedOr("Price", "price"));
            Assert.Equal(19.99, new BsonDocument { { "price", "19.99" } }.GetDoubleCoercedOr("Price", "price"));
            Assert.Equal(3.0, new BsonDocument { { "price", "n/a" } }.GetDoubleCoercedOr("Price", "price", 3.0));
            Assert.Equal(0.0, new BsonDocument().GetDoubleCoercedOr("Price", "price"));
        }

        /// <summary>
        /// Proves GetIntOr truncates a double and a Decimal128 and range-checks the narrowing, returning the fallback
        /// instead of a wrapped value when the number is out of int range, NaN or infinite.
        /// </summary>
        [Fact]
        public void GetIntOr_RangeChecksAndTruncates()
        {
            BsonDocument doc = new BsonDocument
            {
                { "dbl", 12.9 },
                { "dec", new Decimal128(42.7m) },
                { "big", 5000000000L },
                { "huge", 1e30 },
                { "nan", double.NaN },
            };
            Assert.Equal(12, doc.GetIntOr("dbl"));
            Assert.Equal(42, doc.GetIntOr("dec"));
            Assert.Equal(-1, doc.GetIntOr("big", -1));
            Assert.Equal(-1, doc.GetIntOr("huge", -1));
            Assert.Equal(-1, doc.GetIntOr("nan", -1));
        }

        /// <summary>
        /// Proves GetNumberAsStringOrNull keeps an Int64 above 2^53 exact (no double round-trip), which the old
        /// Optimization copy lost.
        /// </summary>
        [Fact]
        public void GetNumberAsStringOrNull_KeepsPrecisionAbove2Pow53()
        {
            BsonDocument doc = new BsonDocument { { "id", 9007199254740993L } };
            Assert.Equal("9007199254740993", doc.GetNumberAsStringOrNull("id"));
        }

        /// <summary>
        /// Proves GetNumberAsStringOrNull renders a numeric value in integral form and returns null for a string or a
        /// missing key.
        /// </summary>
        [Fact]
        public void GetNumberAsStringOrNull_RendersIntegralForm()
        {
            BsonDocument doc = new BsonDocument { { "id", 4200000000L }, { "d", 12.9 }, { "s", "x" } };
            Assert.Equal("4200000000", doc.GetNumberAsStringOrNull("id"));
            Assert.Equal("12", doc.GetNumberAsStringOrNull("d"));
            Assert.Null(doc.GetNumberAsStringOrNull("s"));
            Assert.Null(doc.GetNumberAsStringOrNull("absent"));
        }

        /// <summary>
        /// Proves GetStringOrNull keeps an empty string but returns null for a wrong type, BsonNull or a missing key.
        /// </summary>
        [Fact]
        public void GetStringOrNull_StrictString_ElseNull()
        {
            BsonDocument doc = Sample();
            Assert.Equal("widget", doc.GetStringOrNull("name"));
            Assert.Null(doc.GetStringOrNull("absent"));
            Assert.Null(doc.GetStringOrNull("nothing"));
            Assert.Null(doc.GetStringOrNull("count"));
        }

        /// <summary>
        /// Proves GetStringOr returns the string only for a real BSON string and otherwise the fallback, so a numeric
        /// or null field never renders as text.
        /// </summary>
        [Fact]
        public void GetStringOr_ReadsOrFallsBack()
        {
            BsonDocument doc = Sample();
            Assert.Equal("widget", doc.GetStringOr("name"));
            Assert.Equal("def", doc.GetStringOr("absent", "def"));
            Assert.Equal("def", doc.GetStringOr("nothing", "def"));
            Assert.Equal("def", doc.GetStringOr("count", "def"));
        }

        /// <summary>
        /// Proves the primary key wins even when it is unusable and the fallback key is consulted only when the
        /// primary is entirely absent, matching the hybrid-casing cache reads.
        /// </summary>
        [Fact]
        public void GetTrimmedStringOrNull_PascalCamel_FirstPresentKeyWins()
        {
            BsonDocument primaryBad = new BsonDocument { { "Sku", 7 }, { "sku", "legacy" } };
            Assert.Null(primaryBad.GetTrimmedStringOrNull("Sku", "sku"));

            BsonDocument fallback = new BsonDocument { { "sku", "  legacy  " } };
            Assert.Equal("legacy", fallback.GetTrimmedStringOrNull("Sku", "sku"));

            BsonDocument primaryGood = new BsonDocument { { "Sku", "pascal" }, { "sku", "legacy" } };
            Assert.Equal("pascal", primaryGood.GetTrimmedStringOrNull("Sku", "sku"));
        }

        /// <summary>
        /// Proves GetTrimmedStringOrNull trims a string and treats a blank result as absent while rejecting non-strings.
        /// </summary>
        [Fact]
        public void GetTrimmedStringOrNull_TrimsAndCollapsesBlank()
        {
            BsonDocument doc = new BsonDocument
            {
                { "padded", "  hi  " },
                { "blank", "   " },
                { "num", 5 },
                { "nul", BsonNull.Value },
            };
            Assert.Equal("hi", doc.GetTrimmedStringOrNull("padded"));
            Assert.Null(doc.GetTrimmedStringOrNull("blank"));
            Assert.Null(doc.GetTrimmedStringOrNull("num"));
            Assert.Null(doc.GetTrimmedStringOrNull("nul"));
            Assert.Null(doc.GetTrimmedStringOrNull("absent"));
        }

        /// <summary>
        /// Proves Has is true only for an element that exists and is neither BsonNull nor missing, so a caller can
        /// distinguish an absent field from a stored null.
        /// </summary>
        [Fact]
        public void Has_TrueForPresent_FalseForMissingOrNull()
        {
            BsonDocument doc = Sample();
            Assert.True(doc.Has("name"));
            Assert.False(doc.Has("nothing"));
            Assert.False(doc.Has("absent"));
        }

        /// <summary>
        /// Proves the strict numeric readers convert a numeric field and otherwise return the supplied fallback, so a
        /// partially populated document never throws.
        /// </summary>
        [Fact]
        public void NumericGetters_ReadOrFallBack()
        {
            BsonDocument doc = Sample();
            Assert.Equal(7, doc.GetIntOr("count"));
            Assert.Equal(-1, doc.GetIntOr("name", -1));
            Assert.Equal(9000000000L, doc.GetLongOr("big"));
            Assert.Equal(12.5, doc.GetDoubleOr("price"));
            Assert.Equal(1.0, doc.GetDoubleOr("absent", 1.0));
        }

        /// <summary>
        /// Proves AsStringOrNull returns null for BsonNull instead of the literal text "BsonNull", and AsInt64Or
        /// range-checks a Double instead of wrapping it.
        /// </summary>
        [Fact]
        public void ValueOverloads_DoNotRenderBsonNullOrWrapOverflow()
        {
            Assert.Null(BsonNull.Value.AsStringOrNull());
            Assert.Equal(-1L, new BsonDouble(1e30).AsInt64Or(-1));
            Assert.Equal(-1L, BsonNull.Value.AsInt64Or(-1));
        }
        private static BsonDocument Sample() => new BsonDocument
        {
            { "name", "widget" },
            { "count", 7 },
            { "big", 9000000000L },
            { "price", 12.5 },
            { "active", true },
            { "when", new BsonDateTime(new DateTime(2026, 7, 30, 0, 0, 0, DateTimeKind.Utc)) },
            { "nothing", BsonNull.Value },
        };
    }

    public partial class BsonMapTests
    {
        /// <summary>
        /// Proves GetLongOr logs a Warning and uses the fallback for a Decimal128 outside the decimal range, the
        /// behaviour the Repository.Mongo suite pinned.
        /// </summary>
        [Fact]
        public void GetLongOr_Decimal128OutsideTheDecimalRange_LogsAWarningAndUsesTheFallback()
        {
            BsonDocument doc = new BsonDocument { { "huge", Decimal128.Parse("1E+100") } };

            using (LogStoreCapture logs = LogStoreCapture.Start())
            {
                Assert.Equal(5L, doc.GetLongOr("huge", 5L));

                LogMessage log = Assert.Single(logs.OfLevel(MessageType.Warning));
                Assert.Equal(typeof(OverflowException).FullName, log.ExceptionType);
            }
        }
    }

}
