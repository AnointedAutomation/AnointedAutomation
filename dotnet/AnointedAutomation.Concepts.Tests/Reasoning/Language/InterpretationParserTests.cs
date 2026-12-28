// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Linq;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Reasoning.Language
{
    public class InterpretationParserTests
    {

        [Theory]
        [InlineData("reply-bad-truth.json", RejectionCode.InvalidChoice, "truth")]
        [InlineData("reply-confidence-out-of-range.json", RejectionCode.OutOfRange, "confidence")]
        [InlineData("reply-invented-verse.json", RejectionCode.OutOfRange, "scripture")]
        [InlineData("reply-unknown-sin.json", RejectionCode.InvalidChoice, "sinIds")]
        [InlineData("reply-extra-field.json", RejectionCode.WrongFields, "reply")]
        [InlineData("reply-malformed.json", RejectionCode.MalformedJson, "reply")]
        public void Parse_BadReply_RejectedAndLoggedWithoutReply(string fixture, RejectionCode expectedCode, string expectedField)
        {
            using LogStoreCapture logger = LogStoreCapture.Start();
            string reply = LanguageKit.Golden(fixture);

            InterpretationRejectedException rejected = Assert.Throws<InterpretationRejectedException>(() => InterpretationParser.Parse(reply, "prompt-x", LanguageKit.ModelName));

            Assert.Equal(reply, rejected.Reply);
            Assert.DoesNotContain(reply, rejected.Message);
            Assert.Equal(expectedCode, rejected.Code);
            Assert.Equal(expectedField, rejected.Field);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(MessageType.Error, entry.messageType);
            Assert.Equal(rejected.GetType().FullName, entry.ExceptionType);
            Assert.DoesNotContain(reply, entry.Message);
            Assert.Contains("prompt-x", entry.Message);
            Assert.Contains("code=" + expectedCode, entry.Message);
            Assert.Contains("field=" + expectedField, entry.Message);
            Assert.Contains("replyLength=" + reply.Length, entry.Message);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("1")]
        public void Parse_ConfidenceBounds_Accepted(string value)
        {

            Interpretation result = InterpretationParser.Parse(LanguageKit.Golden("reply-valid.json").Replace("0.9", value), "prompt-x", LanguageKit.ModelName);

            Assert.Equal(double.Parse(value, System.Globalization.CultureInfo.InvariantCulture), result.Confidence);
        }

        [Theory]
        [InlineData("\"confidence\": 0.9", "\"confidence\": -0.1")]
        [InlineData("\"confidence\": 0.9", "\"confidence\": \"0.9\"")]
        [InlineData("\"truth\": \"true\"", "\"truth\": \"True\"")]
        [InlineData("\"truth\": \"true\"", "\"truth\": true")]
        [InlineData("\"Psalms 139:13\"", "\"Hezekiah 3:16\"")]
        [InlineData("\"Psalms 139:13\"", "\"Psalms 139\"")]
        [InlineData("\"sinIds\": [\"Abortion\"]", "\"sinIds\": [\"1\"]")]
        [InlineData("\"sinIds\": [\"Abortion\"]", "\"sinIds\": [\"Omitted367\"]")]
        [InlineData("\"sinIds\": [\"Abortion\"]", "\"sinIds\": [\"abortion\"]")]
        [InlineData("{\"kind\": \"Sin\", \"id\": \"Abortion\"}, {", "{\"kind\": \"Sin\", \"id\": \"NotASin\"}, {")]
        [InlineData("{\"kind\": \"Sin\", \"id\": \"Abortion\"}, {", "{\"kind\": \"sin\", \"id\": \"NotASin\"}, {")]
        [InlineData("{\"kind\": \"Sin\", \"id\": \"Abortion\"}, {", "{\"kind\": \" Sin\", \"id\": \"Abortion\"}, {")]
        [InlineData("\"kind\": \"DivineAttribute\"", "\"kind\": \"Angel\"")]
        [InlineData("\"relation\": \"Violates\"", "\"relation\": \"None\"")]
        [InlineData("\"relation\": \"Violates\"", "\"relation\": \"Loves\"")]
        [InlineData("\"id\": \"Love\"}", "\"id\": \"Love\", \"weight\": 2}")]
        [InlineData("\"explanation\": \"Taking", "\"explanation\": \"\", \"x\": \"Taking")]
        [InlineData("\"truth\": \"true\",", "\"truth\": \"true\", \"truth\": \"false\",")]
        public void Parse_EachViolation_Rejected(string find, string replace)
        {
            var logger = LogStoreCapture.Start();
            string valid = LanguageKit.Golden("reply-valid.json");
            Assert.Contains(find, valid);

            Assert.Throws<InterpretationRejectedException>(() => InterpretationParser.Parse(valid.Replace(find, replace), "prompt-x", LanguageKit.ModelName));
            Assert.Single(logger.Entries);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("[]")]
        [InlineData("{\"truth\":\"true\"}")]
        public void Parse_EmptyOrWrongShape_Rejected(string? reply)
        {
            var logger = LogStoreCapture.Start();
            // A dynamic local carries the possibly null theory value to the non-nullable parameter.
            dynamic? blank = reply;

            Assert.Throws<InterpretationRejectedException>(() => InterpretationParser.Parse(blank, "prompt-x", LanguageKit.ModelName));
            Assert.Single(logger.Entries);
        }

        [Theory]
        [InlineData("\"truth\": \"true\"", "\"truth\": \"unknown\"", TruthValue.Unknown)]
        [InlineData("\"truth\": \"true\"", "\"truth\": \"false\"", TruthValue.False)]
        public void Parse_OtherTruths_Accepted(string find, string replace, TruthValue expected)
        {

            Interpretation result = InterpretationParser.Parse(LanguageKit.Golden("reply-valid.json").Replace(find, replace), "prompt-x", LanguageKit.ModelName);

            Assert.Equal(expected, result.Truth);
        }
        [Fact]
        public void Parse_ValidReply_Accepted()
        {
            var logger = LogStoreCapture.Start();

            Interpretation result = InterpretationParser.Parse(LanguageKit.Golden("reply-valid.json"), "prompt-x", LanguageKit.ModelName);

            Assert.Equal(TruthValue.True, result.Truth);
            Assert.Equal(0.9, result.Confidence);
            Assert.Equal(new[] { ConceptRef.Of(SinId.Abortion), new ConceptRef(ConceptRef.MoralConceptKind, "Murder") }, result.Classification);
            Assert.Equal(new[] { "Exodus 21:22-25", "Jeremiah 1:5", "Psalms 139:13" }, result.Scripture.Select(s => s.ToString()));
            Assert.Equal(new[] { SinId.Abortion }, result.SinIds);
            Assert.Equal(new Assertion(ConceptRef.Of(SinId.Abortion), RelationKind.Violates, new ConceptRef(CanonFacts.AttributeKind, "Love")), Assert.Single(result.Assertions));
            Assert.Empty(logger.Entries);
        }

    }
}
