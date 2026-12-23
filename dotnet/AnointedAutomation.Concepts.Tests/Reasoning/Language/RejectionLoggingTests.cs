// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Reasoning.Language
{
    /// <summary>
    /// Proves that a rejected reply never puts model text into a log entry, exception message, reason,
    /// inner exception or ToString, and that each rejection carries its stable code and field.
    /// </summary>
    public sealed class RejectionLoggingTests
    {
        private const string ActionId = "action:1906";
        private const string Explanation = "Taking an unborn life sheds innocent blood, which God's love forbids.";
        private const string Marker = "PRIVATE-MARKER-86337A27";
        private const string PromptId = "prompt-1906";
        private const string ValidFreeTextReply =
            "{\"answer\":\"God loved the world (John 3:16).\",\"verdict\":\"true\",\"confidence\":0.95," +
            "\"scripture\":[\"John 3:16\"]," +
            "\"originalLanguageWords\":[{\"language\":\"greek\",\"lemma\":\"ἀγαπάω\",\"transliteration\":\"agapao\",\"gloss\":\"to love\",\"reference\":\"John 3:16\"}]}";

        private static readonly ConscienceAction Subject = ConscienceKit.Action(id: ActionId, traits: new[] { "ReadsOwnData" });

        public static IEnumerable<object[]> ConscienceRejectionCodes
        {
            get
            {
                yield return new object[] { RejectionCode.Unknown, "reply" };
                yield return new object[] { RejectionCode.EmptyReply, "reply" };
                yield return new object[] { RejectionCode.MalformedJson, "reply" };
                yield return new object[] { RejectionCode.WrongFields, "reply" };
                yield return new object[] { RejectionCode.InvalidChoice, "facets id" };
                yield return new object[] { RejectionCode.InvalidNumber, "confidence" };
                yield return new object[] { RejectionCode.BlankField, "uncertainty" };
                yield return new object[] { RejectionCode.InvalidReference, "scripture" };
                yield return new object[] { RejectionCode.OutOfRange, "confidence" };
            }
        }

        public static IEnumerable<object[]> PrivateTextCases
        {
            get
            {
                string valid = LanguageKit.Golden("reply-valid.json");
                yield return new object[] { "Interpretation", RejectionCode.EmptyReply, "reply", "   ", false };
                yield return new object[] { "Interpretation", RejectionCode.MalformedJson, "reply", "{\"explanation\":\"" + Marker + "\"", true };
                yield return new object[] { "Interpretation", RejectionCode.WrongFields, "reply", InsertExtraField(valid), true };
                yield return new object[] { "Interpretation", RejectionCode.InvalidChoice, "truth", valid.Replace("\"truth\": \"true\"", "\"truth\": \"" + Marker + "\"").Replace(Explanation, "rest " + Marker), true };
                yield return new object[] { "Interpretation", RejectionCode.InvalidNumber, "confidence", valid.Replace("\"confidence\": 0.9", "\"confidence\": \"" + Marker + "\"").Replace(Explanation, "rest " + Marker), true };
                yield return new object[] { "Interpretation", RejectionCode.BlankField, "explanation", valid.Replace(Explanation, "   ").Replace("\"id\": \"Murder\"", "\"id\": \"" + Marker + "\""), true };
                yield return new object[] { "Interpretation", RejectionCode.InvalidReference, "scripture", valid.Replace("\"Exodus 21:22-25\"", "\"" + Marker + " 1:1\"").Replace(Explanation, "rest " + Marker), true };
                yield return new object[] { "Interpretation", RejectionCode.OutOfRange, "confidence", valid.Replace("\"confidence\": 0.9", "\"confidence\": 1.5").Replace(Explanation, "rest " + Marker), true };

                yield return new object[] { "FreeText", RejectionCode.EmptyReply, "reply", "   ", false };
                yield return new object[] { "FreeText", RejectionCode.MalformedJson, "reply", "{\"answer\":\"" + Marker + "\"", true };
                yield return new object[] { "FreeText", RejectionCode.WrongFields, "reply", InsertExtraField(ValidFreeTextReply), true };
                yield return new object[] { "FreeText", RejectionCode.InvalidChoice, "verdict", ValidFreeTextReply.Replace("\"verdict\":\"true\"", "\"verdict\":\"" + Marker + "\"").Replace("God loved the world", "rest " + Marker), true };
                yield return new object[] { "FreeText", RejectionCode.InvalidNumber, "confidence", ValidFreeTextReply.Replace("\"confidence\":0.95", "\"confidence\":\"" + Marker + "\"").Replace("God loved the world", "rest " + Marker), true };
                yield return new object[] { "FreeText", RejectionCode.BlankField, "lemma", ValidFreeTextReply.Replace("God loved the world", "rest " + Marker).Replace("\"lemma\":\"ἀγαπάω\"", "\"lemma\":\"\""), true };
                yield return new object[] { "FreeText", RejectionCode.InvalidReference, "scripture", ValidFreeTextReply.Replace("God loved the world", "rest " + Marker).Replace("\"John 3:16\"", "\"" + Marker + " 1:1\""), true };
                yield return new object[] { "FreeText", RejectionCode.OutOfRange, "confidence", ValidFreeTextReply.Replace("God loved the world", "rest " + Marker).Replace("\"confidence\":0.95", "\"confidence\":1.5"), true };

                yield return new object[] { "Conscience", RejectionCode.EmptyReply, "reply", "   ", false };
                yield return new object[] { "Conscience", RejectionCode.MalformedJson, "reply", "{\"summary\":\"" + Marker + "\"", true };
                yield return new object[] { "Conscience", RejectionCode.WrongFields, "reply", InsertExtraField(ConscienceKit.Reply(summary: "rest " + Marker)), true };
                yield return new object[] { "Conscience", RejectionCode.InvalidChoice, "facets id", ConscienceKit.ReplyWithFacetEdits(unknownFacet: Marker).Replace("The action loves God and neighbor.", "rest " + Marker), true };
                yield return new object[] { "Conscience", RejectionCode.BlankField, "uncertainty", ConscienceKit.Reply(certain: false, uncertainty: " ", summary: "rest " + Marker), true };
            }
        }

        /// <summary>
        /// Proves that each rejection carries its code and schema field, one Error log with the ids,
        /// position and reply length, and the reply is still available to the caller.
        /// </summary>
        [Theory]
        [MemberData(nameof(PrivateTextCases))]
        public void EachFailure_HasItsCode(string parser, RejectionCode code, string field, string reply, bool markerInReply)
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            InterpretationRejectedException rejected = Assert.Throws<InterpretationRejectedException>(() => Parse(parser, reply));

            Assert.Equal(code, rejected.Code);
            Assert.Equal(field, rejected.Field);
            Assert.Equal(reply, rejected.Reply);
            if (markerInReply)
            {
                Assert.Contains(Marker, rejected.Reply, StringComparison.Ordinal);
            }

            LogMessage entry = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Error, entry.messageType);
            Assert.Contains("code=" + code, entry.Message, StringComparison.Ordinal);
            Assert.Contains("field=" + field, entry.Message, StringComparison.Ordinal);
            Assert.Contains("replyLength=" + reply.Length, entry.Message, StringComparison.Ordinal);
            Assert.Contains("model=" + ModelFor(parser), entry.Message, StringComparison.Ordinal);
            string owner = parser.Equals("Conscience", StringComparison.Ordinal) ? "action " + ActionId : "prompt " + PromptId;
            Assert.Contains(owner, entry.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves that malformed JSON keeps its line and byte position as numbers in the log.</summary>
        [Fact]
        public void MalformedJson_KeepsPositionAsNumbers()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();
            string reply = "{\n  \"answer\": \"" + Marker + "\"\n";

            InterpretationRejectedException rejected = Assert.Throws<InterpretationRejectedException>(() => FreeTextAnswerParser.Parse(reply, PromptId, LanguageKit.ModelName));

            Assert.Equal(RejectionCode.MalformedJson, rejected.Code);
            Assert.True(rejected.Position.HasValue);
            ReplyPosition position = rejected.Position.Value;
            LogMessage entry = Assert.Single(capture.Entries);
            Assert.Contains("position=" + position.Line + ":" + position.BytePosition, entry.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, entry.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that no log entry, exception message, reason, inner exception or ToString contains
        /// the private marker placed in the bad value, an extra field name or the rest of the reply.
        /// </summary>
        [Theory]
        [MemberData(nameof(PrivateTextCases))]
        public void NoPrivateTextInLogs(string parser, RejectionCode code, string field, string reply, bool markerInReply)
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            InterpretationRejectedException rejected = Assert.Throws<InterpretationRejectedException>(() => Parse(parser, reply));

            Assert.Equal(code, rejected.Code);
            Assert.Equal(field, rejected.Field);
            if (markerInReply)
            {
                Assert.Contains(Marker, rejected.Reply, StringComparison.Ordinal);
            }

            Assert.DoesNotContain(Marker, rejected.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, rejected.Reason, StringComparison.Ordinal);
            Assert.Null(rejected.InnerException);
            Assert.DoesNotContain(Marker, rejected.ToString(), StringComparison.Ordinal);

            LogMessage entry = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Error, entry.messageType);
            Assert.Equal(rejected.GetType().FullName, entry.ExceptionType);
            string entryMessage = entry.Message ?? throw new InvalidOperationException("The log entry has no message.");
            string entryExceptionType = entry.ExceptionType ?? throw new InvalidOperationException("The log entry has no exception type.");
            Assert.DoesNotContain(Marker, entryMessage, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, entryExceptionType, StringComparison.Ordinal);
            if (entry.Properties != null)
            {
                Assert.DoesNotContain(Marker, entry.Properties, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves that the Conscience rejection logger never logs private text for any RejectionCode,
        /// including the number and reference codes its schema does not produce from a reply.
        /// </summary>
        [Theory]
        [MemberData(nameof(ConscienceRejectionCodes))]
        public void NoPrivateTextInLogs_ConscienceEveryRejectionCode(RejectionCode code, string field)
        {
            using LogStoreCapture capture = LogStoreCapture.Start();
            string reply = ConscienceKit.Reply(summary: "rest " + Marker);
            InterpretationRejectedException rejected = new InterpretationRejectedException(code, field, reply);
            RejectionContext context = new RejectionContext("Conscience", "action", ActionId, ConscienceKit.ModelName);

            InterpretationParser.LogRejected(rejected, context, reply);

            Assert.DoesNotContain(Marker, rejected.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, rejected.Reason, StringComparison.Ordinal);
            Assert.Null(rejected.InnerException);
            Assert.DoesNotContain(Marker, rejected.ToString(), StringComparison.Ordinal);

            LogMessage entry = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Error, entry.messageType);
            Assert.Equal(rejected.GetType().FullName, entry.ExceptionType);
            string entryMessage = entry.Message ?? throw new InvalidOperationException("The log entry has no message.");
            Assert.DoesNotContain(Marker, entryMessage, StringComparison.Ordinal);
            Assert.Contains("code=" + code, entryMessage, StringComparison.Ordinal);
            Assert.Contains("field=" + field, entryMessage, StringComparison.Ordinal);
            Assert.Contains("replyLength=" + reply.Length, entryMessage, StringComparison.Ordinal);
            Assert.Contains("model=" + ConscienceKit.ModelName, entryMessage, StringComparison.Ordinal);
            Assert.Contains("action " + ActionId, entryMessage, StringComparison.Ordinal);
        }

        /// <summary>Proves that the reply stays available on the exception for deliberate local inspection.</summary>
        [Fact]
        public void Reply_StillAvailableToCaller()
        {
            string reply = ValidFreeTextReply.Replace("God loved the world", Marker).Replace("\"verdict\":\"true\"", "\"verdict\":\"" + Marker + "\"");

            InterpretationRejectedException rejected = Assert.Throws<InterpretationRejectedException>(() => FreeTextAnswerParser.Parse(reply, PromptId, LanguageKit.ModelName));

            Assert.Equal(reply, rejected.Reply);
            Assert.Contains(Marker, rejected.Reply, StringComparison.Ordinal);
        }

        /// <summary>Proves that ToString never includes the reply, and the old constructor sets Unknown.</summary>
        [Fact]
        public void ToString_DoesNotIncludeReply_AndOldConstructorIsUnknown()
        {
            InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.InvalidChoice, "truth", "Raw " + Marker);

            Assert.Equal(RejectionCode.Unknown, new InterpretationRejectedException("old reason", "Raw " + Marker, null).Code);
            Assert.DoesNotContain(Marker, rejected.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, rejected.Reason, StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, rejected.ToString(), StringComparison.Ordinal);
            Assert.Null(rejected.InnerException);
        }

        /// <summary>Proves that a valid reply still parses unchanged and logs nothing.</summary>
        [Fact]
        public void ValidReply_Unchanged()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            Interpretation interpretation = InterpretationParser.Parse(LanguageKit.Golden("reply-valid.json"), PromptId, LanguageKit.ModelName);
            FreeTextAnswer answer = FreeTextAnswerParser.Parse(ValidFreeTextReply, PromptId, LanguageKit.ModelName);
            JudgmentReply judgment = ConscienceReplyParser.Parse(ConscienceKit.Reply(), Subject, ConscienceKit.ModelName);

            Assert.Equal(TruthValue.True, interpretation.Truth);
            Assert.Equal(0.9, interpretation.Confidence);
            Assert.Equal("God loved the world (John 3:16).", answer.Answer);
            Assert.Equal(0.95, answer.Confidence);
            Assert.True(judgment.Certain);
            Assert.Equal(ConscienceCharter.Facets.Count, judgment.Upheld.Count + judgment.Violated.Count);
            Assert.Empty(capture.Entries);
        }

        private static string InsertExtraField(string validReply)
        {
            return "{\"" + Marker + "\":\"x\"," + validReply.Substring(1);
        }

        private static string ModelFor(string parser)
        {
            return parser.Equals("Conscience", StringComparison.Ordinal) ? ConscienceKit.ModelName : LanguageKit.ModelName;
        }

        private static object Parse(string parser, string reply)
        {
            switch (parser)
            {
                case "Interpretation":
                    return InterpretationParser.Parse(reply, PromptId, LanguageKit.ModelName);
                case "FreeText":
                    return FreeTextAnswerParser.Parse(reply, PromptId, LanguageKit.ModelName);
                case "Conscience":
                    return ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName);
                default:
                    throw new ArgumentOutOfRangeException(nameof(parser), parser, "Unknown parser.");
            }
        }
    }
}
