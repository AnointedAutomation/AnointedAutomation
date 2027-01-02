// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// Strictly parses a judgment reply into a <see cref="JudgmentReply"/>. Any deviation from
    /// <see cref="ConsciencePromptComposer.ReplySchema"/> (malformed JSON, a missing, extra or duplicate
    /// field, an unknown tenet or facet name, a facet answered twice or not at all, a certain reply that
    /// reports a violation without a loving alternative, or a certain reply with no summary) rejects the
    /// whole reply with <see cref="InterpretationRejectedException"/>, logged once at Error with the
    /// rejection code, field, position and reply length. A reply is never patched.
    /// </summary>
    public static class ConscienceReplyParser
    {

        private const string AaDuplicateLiteral1 = "upheld";
        private const string AaDuplicateLiteral2 = "uncertainty";
        private const string AaDuplicateLiteral3 = "lovingAlternative";
        private const string AaDuplicateLiteral4 = "summary";
        private const string AaDuplicateLiteral5 = "tenet";
        private const string FacetsField = "facets";
        private const string TenetsField = "tenets";

        private static readonly string[] AffectedFields = { "agentId", "effect" };
        private static readonly string[] FacetFields = { "id", AaDuplicateLiteral1, "why" };
        private static readonly string[] RootFields =
        {
            "tenets",
            "facets",
            "affected",
            "certain",
            AaDuplicateLiteral2,
            AaDuplicateLiteral3,
            AaDuplicateLiteral4,
        };

        private static readonly string[] TenetFields = { AaDuplicateLiteral5, AaDuplicateLiteral1, "why" };

        /// <summary>
        /// Parses a judgment reply.
        /// </summary>
        /// <param name="reply">The raw reply text.</param>
        /// <param name="action">The action the reply answers; not null.</param>
        /// <param name="model">The model name, for the log; not blank.</param>
        /// <returns>The validated reply.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        /// <exception cref="ArgumentException">The model is blank.</exception>
        /// <exception cref="InterpretationRejectedException">The reply is not a valid judgment reply.</exception>
        public static JudgmentReply Parse(string reply, ConscienceAction action, string model)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("A judgment reply needs the model name.", nameof(model));
            }

            RejectionContext context = new RejectionContext("Conscience", "action", action.Id, model);
            try
            {
                if (string.IsNullOrWhiteSpace(reply))
                {
                    throw new InterpretationRejectedException(RejectionCode.EmptyReply, "reply", reply);
                }

                return ParseStrict(reply, action);
            }
            catch (InterpretationRejectedException exception)
            {
                InterpretationParser.LogRejected(exception, context, reply);
                throw;
            }
            catch (JsonException exception)
            {
                throw InterpretationParser.LogRejected(InterpretationParser.FromJson(exception, reply), context, reply);
            }
        }

        /// <summary>
        /// Parses and validates the reply.
        /// </summary>
        /// <param name="reply">The raw reply.</param>
        /// <param name="action">The action judged.</param>
        /// <returns>The validated reply.</returns>
        private static JudgmentReply ParseStrict(string reply, ConscienceAction action)
        {
            using (JsonDocument document = JsonDocument.Parse(reply))
            {
                JsonElement root = document.RootElement;
                RequireExactFields(root, "reply", RootFields, reply);

                Dictionary<Tenet, bool> tenets = ReadTenets(root, reply);
                List<CharterFacetId> upheld = new List<CharterFacetId>();
                List<CharterFacetId> violated = new List<CharterFacetId>();
                ReadFacets(root, upheld, violated, reply);
                List<Neighbor> affected = ReadAffected(root, action, reply);
                bool certain = RequireBool(root, "certain", reply);
                string uncertainty = RequireString(root, AaDuplicateLiteral2, reply);
                if (!certain && string.IsNullOrWhiteSpace(uncertainty))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, AaDuplicateLiteral2, reply);
                }

                string? lovingAlternative = ReadOptionalString(root, AaDuplicateLiteral3, reply);
                string summary = RequireString(root, AaDuplicateLiteral4, reply);
                if (string.IsNullOrWhiteSpace(summary))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, AaDuplicateLiteral4, reply);
                }

                if (certain && violated.Count > 0 && string.IsNullOrWhiteSpace(lovingAlternative))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, AaDuplicateLiteral3, reply);
                }

                return new JudgmentReply(tenets, (upheld, violated), affected, certain, uncertainty, lovingAlternative, summary);
            }
        }

        /// <summary>
        /// Reads the affected neighbors and matches them to the action's own neighbors by agent id; an id the
        /// action never named becomes an indirect described agent.
        /// </summary>
        /// <param name="root">The reply object.</param>
        /// <param name="action">The action judged.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The neighbors, in reply order.</returns>
        private static List<Neighbor> ReadAffected(JsonElement root, ConscienceAction action, string reply)
        {
            List<Neighbor> affected = new List<Neighbor>();
            foreach (JsonElement item in RequireArray(root, "affected", reply).EnumerateArray())
            {
                RequireExactFields(item, "affected item", AffectedFields, reply);
                string agentId = RequireString(item, "agentId", reply);
                string effect = RequireString(item, "effect", reply);
                if (string.IsNullOrWhiteSpace(agentId) || string.IsNullOrWhiteSpace(effect))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, "affected item", reply);
                }

                Neighbor? named = null;
                for (int i = 0; i < action.Affects.Count; i++)
                {
                    if (string.Equals(action.Affects[i].Agent.Id, agentId, StringComparison.Ordinal))
                    {
                        named = action.Affects[i];
                        break;
                    }
                }

                if (named == null)
                {
                    affected.Add(new Neighbor(new DescribedAgent(agentId, "named by judgment"), effect, false));
                }
                else
                {
                    affected.Add(new Neighbor(named.Agent, effect, named.isDirect));
                }
            }

            return affected;
        }

        /// <summary>
        /// Reads a facet name exactly and requires that the charter holds it.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The facet id.</returns>
        private static CharterFacetId ReadFacet(string name, string reply)
        {
            CharterFacetId id;
            if (!Enum.TryParse(name, false, out id) || !string.Equals(id.ToString(), name, StringComparison.Ordinal)
                || id == CharterFacetId.Unknown)
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, "facets id", reply);
            }

            if (!ConscienceCharter.Facets.Any(facet => facet.Id == id))
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, "facets id", reply);
            }

            return id;
        }

        /// <summary>
        /// Reads every facet, which must appear exactly once each, in charter order.
        /// </summary>
        /// <param name="root">The reply object.</param>
        /// <param name="upheld">The facets answered upheld, in charter order.</param>
        /// <param name="violated">The facets answered violated, in charter order.</param>
        /// <param name="reply">The raw reply.</param>
        private static void ReadFacets(JsonElement root, List<CharterFacetId> upheld, List<CharterFacetId> violated, string reply)
        {
            JsonElement array = RequireArray(root, FacetsField, reply);
            if (array.GetArrayLength() != ConscienceCharter.Facets.Count)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, FacetsField, reply);
            }

            Dictionary<CharterFacetId, bool> answers = new Dictionary<CharterFacetId, bool>();
            foreach (JsonElement item in array.EnumerateArray())
            {
                RequireExactFields(item, "facet", FacetFields, reply);
                string name = RequireString(item, "id", reply);
                CharterFacetId id = ReadFacet(name, reply);
                if (answers.ContainsKey(id))
                {
                    throw new InterpretationRejectedException(RejectionCode.WrongFields, FacetsField, reply);
                }

                answers.Add(id, RequireBool(item, AaDuplicateLiteral1, reply));
                if (string.IsNullOrWhiteSpace(RequireString(item, "why", reply)))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, "facets why", reply);
                }
            }

            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacetId id = ConscienceCharter.Facets[i].Id;
                bool answer;
                if (!answers.TryGetValue(id, out answer))
                {
                    throw new InterpretationRejectedException(RejectionCode.WrongFields, FacetsField, reply);
                }

                if (answer)
                {
                    upheld.Add(id);
                }
                else
                {
                    violated.Add(id);
                }
            }
        }

        /// <summary>
        /// Reads a string member that may be null.
        /// </summary>
        /// <param name="element">The object.</param>
        /// <param name="field">The member name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The text, or null when the member is JSON null or blank.</returns>
        private static string? ReadOptionalString(JsonElement element, string field, string reply)
        {
            JsonElement value = element.GetProperty(field);
            if (value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }

            string? text = value.GetString();
            if (text == null || string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return text;
        }

        /// <summary>
        /// Reads a tenet name exactly.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The tenet.</returns>
        private static Tenet ReadTenet(string name, string reply)
        {
            Tenet tenet;
            if (!Enum.TryParse(name, false, out tenet) || !string.Equals(tenet.ToString(), name, StringComparison.Ordinal)
                || tenet == Tenet.Unknown)
            {
                throw new InterpretationRejectedException(RejectionCode.InvalidChoice, "tenets tenet", reply);
            }

            return tenet;
        }

        /// <summary>
        /// Reads both tenets, which must appear exactly once each.
        /// </summary>
        /// <param name="root">The reply object.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>Whether each tenet is upheld.</returns>
        private static Dictionary<Tenet, bool> ReadTenets(JsonElement root, string reply)
        {
            JsonElement array = RequireArray(root, TenetsField, reply);
            if (array.GetArrayLength() != 2)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, TenetsField, reply);
            }

            Dictionary<Tenet, bool> tenets = new Dictionary<Tenet, bool>();
            foreach (JsonElement item in array.EnumerateArray())
            {
                RequireExactFields(item, AaDuplicateLiteral5, TenetFields, reply);
                string name = RequireString(item, AaDuplicateLiteral5, reply);
                Tenet tenet = ReadTenet(name, reply);
                if (tenets.ContainsKey(tenet))
                {
                    throw new InterpretationRejectedException(RejectionCode.WrongFields, TenetsField, reply);
                }

                tenets.Add(tenet, RequireBool(item, AaDuplicateLiteral1, reply));
                if (string.IsNullOrWhiteSpace(RequireString(item, "why", reply)))
                {
                    throw new InterpretationRejectedException(RejectionCode.BlankField, "tenets why", reply);
                }
            }

            if (!tenets.ContainsKey(Tenet.LoveGod) || !tenets.ContainsKey(Tenet.LoveNeighbor))
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, TenetsField, reply);
            }

            return tenets;
        }

        /// <summary>
        /// Requires an array member.
        /// </summary>
        /// <param name="element">The object.</param>
        /// <param name="field">The member name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The array.</returns>
        private static JsonElement RequireArray(JsonElement element, string field, string reply)
        {
            JsonElement value = element.GetProperty(field);
            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }

            return value;
        }

        /// <summary>
        /// Requires a boolean member.
        /// </summary>
        /// <param name="element">The object.</param>
        /// <param name="field">The member name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The value.</returns>
        private static bool RequireBool(JsonElement element, string field, string reply)
        {
            JsonElement value = element.GetProperty(field);
            if (value.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (value.ValueKind == JsonValueKind.False)
            {
                return false;
            }

            throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
        }

        /// <summary>
        /// Requires an object with exactly the given fields, each once.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <param name="where">What the element is, for the message.</param>
        /// <param name="fields">The allowed fields.</param>
        /// <param name="reply">The raw reply.</param>
        private static void RequireExactFields(JsonElement element, string where, string[] fields, string reply)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, where, reply);
            }

            HashSet<string> allowed = new HashSet<string>(fields, StringComparer.Ordinal);
            List<string> names = element.EnumerateObject().Select(property => property.Name).ToList();
            string? unknown = names.FirstOrDefault(name => !allowed.Contains(name));
            if (unknown != null)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, where, reply);
            }

            HashSet<string> seen = new HashSet<string>(names, StringComparer.Ordinal);
            IGrouping<string, string>? duplicate = names.GroupBy(name => name, StringComparer.Ordinal)
                .FirstOrDefault(group => group.Count() > 1);
            if (duplicate != null)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, duplicate.Key, reply);
            }

            string? missing = fields.FirstOrDefault(field => !seen.Contains(field));
            if (missing != null)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, missing, reply);
            }
        }

        /// <summary>
        /// Requires a string member.
        /// </summary>
        /// <param name="element">The object.</param>
        /// <param name="field">The member name.</param>
        /// <param name="reply">The raw reply.</param>
        /// <returns>The text.</returns>
        private static string RequireString(JsonElement element, string field, string reply)
        {
            JsonElement value = element.GetProperty(field);
            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }

            string? text = value.GetString();
            if (text == null)
            {
                throw new InterpretationRejectedException(RejectionCode.WrongFields, field, reply);
            }

            return text;
        }
    }
}
