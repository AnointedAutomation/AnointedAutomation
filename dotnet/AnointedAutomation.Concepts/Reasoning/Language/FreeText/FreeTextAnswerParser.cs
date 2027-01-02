// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Concepts.Reasoning.Language.FreeText
{
    /// <summary>
    /// Strictly parses a reply to a free-text question. Any deviation from <see cref="FreeTextPromptComposer.ReplySchema"/>
    /// (malformed JSON, a missing, extra or duplicate field, a verdict or language outside its list, a confidence outside
    /// 0..1, a blank answer or word field, or a verse that is not a well formed reference) rejects the whole reply with
    /// <see cref="InterpretationRejectedException"/>, logged once at Error through LogMessage with the rejection code,
    /// field, position and reply length. A reply is never patched. Logged through <see cref="InterpretationParser.LogRejected"/>.
    /// </summary>
    public static class FreeTextAnswerParser
    {

        private const string AaDuplicateLiteral1 = "verdict";
        private const string AaDuplicateLiteral2 = "scripture";
        private const string AaDuplicateLiteral3 = "language";
        private const string AaDuplicateLiteral4 = "reference";
        private const string AaDuplicateLiteral5 = "reply";
        private const string FreeTextConfidenceField = "confidence";
        private const string PromptLabel = "prompt";
        private const string ReplyKind = "Free-text";

        private static readonly string[] RootFields = { "answer", AaDuplicateLiteral1, "confidence", AaDuplicateLiteral2, "originalLanguageWords" };
        private static readonly string[] WordFields = { AaDuplicateLiteral3, "lemma", "transliteration", "gloss", AaDuplicateLiteral4 };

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
                throw InterpretationParser.LogRejected(InterpretationParser.FromJson(ex, reply), context, reply);
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentOutOfRangeException)
            {
                throw InterpretationParser.LogRejected(
                    new InterpretationRejectedException(
                        ex is FormatException ? RejectionCode.InvalidReference : RejectionCode.OutOfRange,
                        ex is ArgumentOutOfRangeException range && !string.IsNullOrEmpty(range.ParamName) ? range.ParamName : AaDuplicateLiteral5,
                        reply),
                    context,
                    reply);
            }
        }

        private static FreeTextAnswer ParseStrict(string reply, string promptId, string model, RejectionContext context)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InterpretationRejectedException(RejectionCode.EmptyReply, AaDuplicateLiteral5, reply);
            }

            using (JsonDocument document = JsonDocument.Parse(reply))
            {
                JsonElement root = document.RootElement;
                InterpretationParser.RequireExactFields(root, AaDuplicateLiteral5, RootFields, reply);

                string answer = RequireNonBlank(root, "answer", reply);
                TruthValue verdict = InterpretationParser.ReadTruth(InterpretationParser.RequireString(root, AaDuplicateLiteral1, reply), AaDuplicateLiteral1, reply);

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
                foreach (JsonElement item in InterpretationParser.RequireArray(root, AaDuplicateLiteral2, reply).EnumerateArray())
                {
                    string text = InterpretationParser.RequireStringValue(item, "scripture item", reply);
                    scripture.Add(InterpretationParser.ReadReference(text, AaDuplicateLiteral2, reply, context));
                }

                List<OriginalLanguageWord> words = new List<OriginalLanguageWord>();
                foreach (JsonElement item in InterpretationParser.RequireArray(root, "originalLanguageWords", reply).EnumerateArray())
                {
                    InterpretationParser.RequireExactFields(item, "original-language word", WordFields, reply);
                    words.Add(new OriginalLanguageWord(
                        ReadLanguage(InterpretationParser.RequireString(item, AaDuplicateLiteral3, reply), reply),
                        RequireNonBlank(item, "lemma", reply),
                        RequireNonBlank(item, "transliteration", reply),
                        RequireNonBlank(item, "gloss", reply),
                        InterpretationParser.ReadReference(RequireNonBlank(item, AaDuplicateLiteral4, reply), AaDuplicateLiteral4, reply, context)));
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

            throw new InterpretationRejectedException(RejectionCode.InvalidChoice, AaDuplicateLiteral3, reply);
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
