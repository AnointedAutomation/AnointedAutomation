// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Concepts.Reasoning.Language
{
    /// <summary>
    /// The safe log context for a rejected reply: what kind of reply, the id label and value, and the model.
    /// </summary>
    internal sealed class RejectionContext
    {
        public RejectionContext(string kind, string ownerLabel, string owner, string model)
        {
            Kind = kind;
            OwnerLabel = ownerLabel;
            Owner = owner;
            Model = model;
        }

        public string Kind { get; }

        public string Model { get; }

        public string Owner { get; }

        public string OwnerLabel { get; }
    }

    /// <summary>
    /// Strictly parses a language model reply into an <see cref="Interpretation"/>. Any deviation
    /// from <see cref="PromptComposer.ReplySchema"/> (malformed JSON, a missing, extra or duplicate
    /// field, a truth outside true/false/unknown, a confidence outside 0..1, a scripture reference
    /// that does not parse or is out of chapter bounds, or a SinId not in <see cref="SinCatalog"/>)
    /// rejects the whole reply with <see cref="InterpretationRejectedException"/>, logged once at
    /// Error with the rejection code, field, position and reply length. A reply is never patched.
    /// </summary>
    public static class InterpretationParser
    {
        private const string ConfidenceFieldName = "confidence";
        private const string LanguageOwnerLabel = "prompt";
        private const string LanguageReplyKind = "Language";

        private static readonly string[] AssertionFields = { "subject", "relation", "object" };

        private static readonly string[] ConceptFields = { "kind", "id" };

        /// <summary>
        /// The concept kinds a reply may use; any other kind (including a different casing) is rejected.
        /// </summary>
        public static readonly IReadOnlyList<string> KnownKinds = Array.AsReadOnly(new[]
        {
            ConceptRef.SinKind,
            ConceptRef.MoralConceptKind,
            CanonFacts.AttributeKind,
            CanonFacts.CategoryKind,
            CanonFacts.CoarseSinKind,
            CanonFacts.ScriptureKind,
            CanonFacts.CharacterKind,
        });

        private static readonly string[] RootFields = { "classification", "truth", "confidence", "explanation", "scripture", "sinIds", "assertions" };

        /// <summary>
        /// Parses a reply.
        /// </summary>
        /// <param name="reply">The raw reply text.</param>
        /// <param name="promptId">The prompt id the reply answers, for the log.</param>
        /// <param name="model">The model name, for the log.</param>
        /// <returns>The validated interpretation.</returns>
        /// <exception cref="InterpretationRejectedException">The reply is not a valid interpretation.</exception>
        public static Interpretation Parse(string reply, string promptId, string model)
        {
            RejectionContext context = new RejectionContext(LanguageReplyKind, LanguageOwnerLabel, promptId, model);
            try
            {
                return ParseStrict(reply, context);
            }
            catch (InterpretationRejectedException ex)
            {
                LogRejected(ex, context, reply);
                throw;
            }
            catch (JsonException ex)
            {
                InterpretationRejectedException rejected = FromJson(ex, reply);
                rejected.Logged = true;
                LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
            catch (FormatException)
            {
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.InvalidReference, "reply", reply);
                rejected.Logged = true;
                LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
            catch (ArgumentOutOfRangeException ex)
            {
                string field = string.IsNullOrEmpty(ex.ParamName) ? "reply" : ex.ParamName;
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.OutOfRange, field, reply);
                rejected.Logged = true;
                LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
        }

        internal static InterpretationRejectedException FromJson(JsonException exception, string reply)
        {
            InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.MalformedJson, "reply", reply);
            if (exception.LineNumber.HasValue && exception.BytePositionInLine.HasValue)
            {
                rejected.Position = new ReplyPosition(exception.LineNumber.Value, exception.BytePositionInLine.Value);
            }

            return rejected;
        }

        internal static void LogRejected(InterpretationRejectedException rejected, RejectionContext context, string reply)
        {
            if (rejected.Logged)
            {
                return;
            }

            rejected.Logged = true;
            LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
        }

        internal static ScriptureReference ReadReference(string text, string field, string reply, RejectionContext context)
        {
            try
            {
                return ScriptureReference.Parse(text);
            }
            catch (FormatException)
            {
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.InvalidReference, field, reply);
                rejected.Logged = true;
                LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
            catch (ArgumentOutOfRangeException)
            {
                InterpretationRejectedException rejected = new InterpretationRejectedException(RejectionCode.OutOfRange, field, reply);
                rejected.Logged = true;
                LogMessage.Error(RejectionMessage(rejected, context, reply), rejected);
                throw rejected;
            }
        }

        internal static TruthValue ReadTruth(string text, string field, string reply)
        {
            if (text.Equals("true", StringComparison.Ordinal))
            {
                return TruthValue.True;
            }

            if (text.Equals("false", StringComparison.Ordinal))
            {
                return TruthValue.False;
            }

            if (text.Equals("unknown", StringComparison.Ordinal))
            {
                return TruthValue.Unknown;
            }

            throw new InterpretationRejectedException(RejectionCode.InvalidChoice, field, reply);
        }

        internal static string RejectionMessage(InterpretationRejectedException rejected, RejectionContext context, string reply)
        {
            int replyLength = reply == null ? 0 : reply.Length;
            return context.Kind + " reply rejected for " + context.OwnerLabel + " " + context.Owner +
                ": code=" + rejected.Code + ", field=" + rejected.Field + ", position=" + FormatPosition(rejected.Position) +
                ", model=" + context.Model + ", replyLength=" + replyLength + ".";
        }

        internal static JsonElement RequireArray(JsonElement element, string field, string reply)
        {
            JsonElement value = element.GetProperty(field);
            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }

            return value;
        }

        /// <summary>
        /// Requires an object with exactly the given fields, each once.
        /// </summary>
        internal static void RequireExactFields(JsonElement element, string where, string[] fields, string reply)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, where, reply);
            }

            HashSet<string> allowed = new HashSet<string>(fields, StringComparer.Ordinal);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string propertyName in element.EnumerateObject().Select(property => property.Name))
            {
                if (!allowed.Contains(propertyName))
                {
                    throw new InterpretationRejectedException(RejectionCode.WrongFields, where, reply);
                }

                if (!seen.Add(propertyName))
                {
                    throw new InterpretationRejectedException(RejectionCode.WrongFields, propertyName, reply);
                }
            }

            string? field = fields.FirstOrDefault(field => !seen.Contains(field));
            if (!ReferenceEquals(field, null))
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }
        }

        internal static string RequireString(JsonElement element, string field, string reply)
        {
            return RequireStringValue(element.GetProperty(field), field, reply);
        }

        internal static string RequireStringValue(JsonElement value, string where, string reply)
        {
            string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (text == null)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, where, reply);
            }

            return text;
        }

        /// <summary>
        /// Resolves a SinId name that is catalogued and not omitted. Numeric or combined names are refused.
        /// </summary>
        /// <param name="name">The exact enum member name.</param>
        /// <param name="sin">The sin when found.</param>
        /// <returns>True when the name is a catalogued sin.</returns>
        internal static bool TryCataloguedSin(string name, out SinId sin)
        {
            sin = default(SinId);
            if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0]) || !Enum.TryParse(name, false, out SinId parsed)
                || !parsed.ToString().Equals(name, StringComparison.Ordinal))
            {
                return false;
            }

            if (!SinCatalog.TryGet(parsed, out SinEntry? entry) || entry.IsOmitted)
            {
                return false;
            }

            sin = parsed;
            return true;
        }

        private static string FormatPosition(ReplyPosition? position)
        {
            if (!position.HasValue)
            {
                return "none";
            }

            return position.Value.Line + ":" + position.Value.BytePosition;
        }

        private static Interpretation ParseStrict(string reply, RejectionContext context)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InterpretationRejectedException(RejectionCode.EmptyReply, "reply", reply);
            }

            using (JsonDocument document = JsonDocument.Parse(reply))
            {
                JsonElement root = document.RootElement;
                RequireExactFields(root, "reply", RootFields, reply);

                List<ConceptRef> classification = new List<ConceptRef>();
                foreach (JsonElement item in RequireArray(root, "classification", reply).EnumerateArray())
                {
                    classification.Add(ReadConcept(item, "classification item", reply));
                }

                TruthValue truth = ReadTruth(RequireString(root, "truth", reply), "truth", reply);

                double confidence = ReadConfidence(root, reply);

                string explanation = RequireString(root, "explanation", reply);
                if (string.IsNullOrWhiteSpace(explanation))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, "explanation", reply);
                }

                List<ScriptureReference> scripture = new List<ScriptureReference>();
                foreach (JsonElement item in RequireArray(root, "scripture", reply).EnumerateArray())
                {
                    string text = RequireStringValue(item, "scripture item", reply);
                    scripture.Add(ReadReference(text, "scripture", reply, context));
                }

                List<SinId> sinIds = new List<SinId>();
                foreach (JsonElement item in RequireArray(root, "sinIds", reply).EnumerateArray())
                {
                    sinIds.Add(ReadSin(RequireStringValue(item, "sinIds item", reply), "sinIds", reply));
                }

                List<Assertion> assertions = new List<Assertion>();
                foreach (JsonElement item in RequireArray(root, "assertions", reply).EnumerateArray())
                {
                    RequireExactFields(item, "assertion", AssertionFields, reply);
                    assertions.Add(new Assertion(
                        ReadConcept(item.GetProperty("subject"), "assertion subject", reply),
                        ReadRelation(RequireString(item, "relation", reply), reply),
                        ReadConcept(item.GetProperty("object"), "assertion object", reply)));
                }

                return new Interpretation(classification, truth, confidence, explanation, scripture, sinIds, assertions);
            }
        }

        private static ConceptRef ReadConcept(JsonElement element, string where, string reply)
        {
            RequireExactFields(element, where, ConceptFields, reply);
            string kind = RequireString(element, "kind", reply);
            string id = RequireString(element, "id", reply);
            if (string.IsNullOrWhiteSpace(kind))
            {
                throw new InterpretationRejectedException(RejectionCode.BlankField, where + " kind", reply);
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InterpretationRejectedException(RejectionCode.BlankField, where + " id", reply);
            }

            if (!KnownKinds.Contains(kind))
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, where + " kind", reply);
            }

            if (kind.Equals(ConceptRef.SinKind, StringComparison.Ordinal))
            {
                return ConceptRef.Of(ReadSin(id, where + " id", reply));
            }

            return new ConceptRef(kind, id);
        }

        private static double ReadConfidence(JsonElement root, string reply)
        {
            JsonElement confidenceElement = root.GetProperty(ConfidenceFieldName);
            if (confidenceElement.ValueKind != JsonValueKind.Number || !confidenceElement.TryGetDouble(out double confidence)
                || !double.IsFinite(confidence))
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidNumber, ConfidenceFieldName, reply);
            }

            if (confidence < 0.0 || confidence > 1.0)
            {
                throw new InterpretationRejectedException(RejectionCode.OutOfRange, ConfidenceFieldName, reply);
            }

            return confidence;
        }

        private static RelationKind ReadRelation(string name, string reply)
        {
            if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0]) || !Enum.TryParse(name, false, out RelationKind relation)
                || !relation.ToString().Equals(name, StringComparison.Ordinal) || relation == RelationKind.None)
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, "relation", reply);
            }

            return relation;
        }

        private static SinId ReadSin(string name, string field, string reply)
        {
            if (!TryCataloguedSin(name, out SinId sin))
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, field, reply);
            }

            return sin;
        }
    }
}
