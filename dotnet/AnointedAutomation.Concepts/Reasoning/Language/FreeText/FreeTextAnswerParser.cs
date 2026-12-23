// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Concepts.Reasoning.Language.FreeText
{
    /// <summary>
    /// Strictly parses a reply to a free-text question. Any deviation from <see cref="FreeTextPromptComposer.ReplySchema"/>
    /// (malformed JSON, a missing, extra or duplicate field, a verdict or language outside its list, a confidence outside
    /// 0..1, a blank answer or word field, or a verse that does not parse or does not exist) rejects the whole reply with
    /// <see cref="InterpretationRejectedException"/>, logged once at Error through LogMessage with the rejection code,
    /// field, position and reply length. A reply is never patched.
    /// </summary>
    public static class FreeTextAnswerParser
    {
        private const string FreeTextConfidenceField = "confidence";
        private const string PromptLabel = "prompt";
        private const string ReplyKind = "Free-text";

        private static readonly string[] RootFields = { "answer", "verdict", "confidence", "scripture", "originalLanguageWords" };
        private static readonly string[] WordFields = { "language", "lemma", "transliteration", "gloss", "reference" };

        /// <summary>
        /// Parses a reply.
        /// </summary>
        /// <param name="reply">The raw reply text.</param>
        /// <param name="promptId">The prompt id the reply answers.</param>
        /// <param name="model">The model name.</param>
        /// <returns>The validated answer.</returns>
        /// <exception cref="InterpretationRejectedException">The reply is not a valid answer.</exception>
        public static FreeTextAnswer Parse(string reply, string promptId, string model)
        {
            RejectionContext context = new RejectionContext(ReplyKind, PromptLabel, promptId, model);
            try
            {
                return ParseStrict(reply, promptId, model, context);
            }
            catch (InterpretationRejectedException ex)
            {
                InterpretationParser.LogRejected(ex, context, reply);
                throw;
            }
            catch (JsonException ex)
            {
                InterpretationRejectedException rejected = InterpretationParser.FromJson(ex, reply);
                rejected.Logged = true;
                LogMessage.Error(InterpretationParser.RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
            catch (FormatException)
            {
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.InvalidReference, "reply", reply);
                rejected.Logged = true;
                LogMessage.Error(InterpretationParser.RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
            catch (ArgumentOutOfRangeException ex)
            {
                string field = string.IsNullOrEmpty(ex.ParamName) ? "reply" : ex.ParamName;
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.OutOfRange, field, reply);
                rejected.Logged = true;
                LogMessage.Error(InterpretationParser.RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
        }

        private static FreeTextAnswer ParseStrict(string reply, string promptId, string model, RejectionContext context)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InterpretationRejectedException(RejectionCode.EmptyReply, "reply", reply);
            }

            using (JsonDocument document = JsonDocument.Parse(reply))
            {
                JsonElement root = document.RootElement;
                InterpretationParser.RequireExactFields(root, "reply", RootFields, reply);

                string answer = RequireNonBlank(root, "answer", reply);
                TruthValue verdict = InterpretationParser.ReadTruth(InterpretationParser.RequireString(root, "verdict", reply), "verdict", reply);

                JsonElement confidenceElement = root.GetProperty(FreeTextConfidenceField);
                if (confidenceElement.ValueKind != JsonValueKind.Number || !confidenceElement.TryGetDouble(out double confidence)
                    || !double.IsFinite(confidence))
                {
                    throw new InterpretationRejectedException(RejectionCode.InvalidNumber, FreeTextConfidenceField, reply);
                }

                if (confidence < 0.0 || confidence > 1.0)
                {
                    throw new InterpretationRejectedException(RejectionCode.OutOfRange, FreeTextConfidenceField, reply);
                }

                List<ScriptureReference> scripture = new List<ScriptureReference>();
                foreach (JsonElement item in InterpretationParser.RequireArray(root, "scripture", reply).EnumerateArray())
                {
                    string text = InterpretationParser.RequireStringValue(item, "scripture item", reply);
                    scripture.Add(InterpretationParser.ReadReference(text, "scripture", reply, context));
                }

                List<OriginalLanguageWord> words = new List<OriginalLanguageWord>();
                foreach (JsonElement item in InterpretationParser.RequireArray(root, "originalLanguageWords", reply).EnumerateArray())
                {
                    InterpretationParser.RequireExactFields(item, "original-language word", WordFields, reply);
                    words.Add(new OriginalLanguageWord(
                        ReadLanguage(InterpretationParser.RequireString(item, "language", reply), reply),
                        RequireNonBlank(item, "lemma", reply),
                        RequireNonBlank(item, "transliteration", reply),
                        RequireNonBlank(item, "gloss", reply),
                        InterpretationParser.ReadReference(RequireNonBlank(item, "reference", reply), "reference", reply, context)));
                }

                return new FreeTextAnswer(answer, verdict, confidence, scripture, words, promptId, model);
            }
        }

        private static OriginalLanguage ReadLanguage(string text, string reply)
        {
            if (text.Equals("hebrew", StringComparison.Ordinal))
            {
                return OriginalLanguage.Hebrew;
            }

            if (text.Equals("aramaic", StringComparison.Ordinal))
            {
                return OriginalLanguage.Aramaic;
            }

            if (text.Equals("greek", StringComparison.Ordinal))
            {
                return OriginalLanguage.Greek;
            }

            throw new InterpretationRejectedException(RejectionCode.InvalidChoice, "language", reply);
        }

        private static string RequireNonBlank(JsonElement element, string field, string reply)
        {
            string value = InterpretationParser.RequireString(element, field, reply);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InterpretationRejectedException(RejectionCode.BlankField, field, reply);
            }

            return value;
        }
    }
}
