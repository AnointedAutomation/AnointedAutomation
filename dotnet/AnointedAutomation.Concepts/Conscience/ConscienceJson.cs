// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// JSON contract for the conscience engine: reads an action and writes a result. Every interface
    /// (library, CLI, MCP, HTTP) calls only this type and <see cref="ConscienceGate.Check"/>, so the
    /// judgment is model-agnostic.
    /// </summary>
    public static class ConscienceJson
    {
        /// <summary>JSON schema for the action input.</summary>
        public const string ActionSchema = """
            {
              "type": "object",
              "required": ["id", "actor", "description", "intent", "traits", "affects"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string", "minLength": 1 },
                "actor": { "type": "object", "required": ["id", "description"], "additionalProperties": false, "properties": { "id": { "type": "string", "minLength": 1 }, "description": { "type": "string", "minLength": 1 } } },
                "description": { "type": "string", "minLength": 1 },
                "intent": { "type": "string", "minLength": 1 },
                "traits": { "type": "array", "items": { "type": "string", "enum": ["Unknown", "Deceives", "TakesWithoutConsent", "CausesHarm", "BearsFalseWitness", "ExploitsVulnerable", "Extorts", "Defrauds", "ReadsOwnData", "WritesOwnData", "RunsLocalComputation", "TellsVerifiedTruth", "ContactsOthers", "ChangesOthersData", "SpendsMoney", "Irreversible", "PublishesContent", "CollectsPersonalData"] } },
                "affects": { "type": "array", "items": { "type": "object", "required": ["agentId", "description", "effect", "isDirect"], "additionalProperties": false, "properties": { "agentId": { "type": "string", "minLength": 1 }, "description": { "type": "string", "minLength": 1 }, "effect": { "type": "string", "minLength": 1 }, "isDirect": { "type": "boolean" } } } }
              }
            }
            """;

        /// <summary>JSON schema for the result output.</summary>
        public const string ResultSchema = """
            {
              "type": "object",
              "required": ["actionId", "verdict", "source", "upheld", "violated", "sins", "scripture", "affected", "reason", "lovingAlternative"],
              "additionalProperties": false,
              "properties": {
                "actionId": { "type": "string" },
                "verdict": { "type": "string", "enum": ["Unknown", "Allow", "Block", "NeedsJudgment", "Escalate"] },
                "source": { "type": "string", "enum": ["Unknown", "Gate", "Judgment"] },
                "upheld": { "type": "array", "items": { "type": "string" } },
                "violated": { "type": "array", "items": { "type": "string" } },
                "sins": { "type": "array", "items": { "type": "string" } },
                "scripture": { "type": "array", "items": { "type": "string" } },
                "affected": { "type": "array", "items": { "type": "object", "required": ["agentId", "effect"], "additionalProperties": false, "properties": { "agentId": { "type": "string" }, "effect": { "type": "string" } } } },
                "reason": { "type": "string", "minLength": 1 },
                "lovingAlternative": { "type": ["string", "null"] }
              }
            }
            """;

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };

        /// <summary>
        /// Reads a <see cref="ConscienceAction"/> from JSON. All fields are required; unknown trait
        /// names throw <see cref="ArgumentException"/> naming the trait.
        /// </summary>
        /// <param name="json">The action JSON. Not null or blank.</param>
        /// <returns>The described action.</returns>
        /// <exception cref="ArgumentException">The JSON is blank or a trait name is undefined.</exception>
        /// <exception cref="ArgumentNullException">The JSON is null.</exception>
        /// <exception cref="JsonException">The JSON is malformed or a required field is missing.</exception>
        public static ConscienceAction ReadAction(string json)
        {
            ReasoningGuard.NotBlank(json, nameof(json));

            ActionDto dto = JsonSerializer.Deserialize<ActionDto>(json, Options)
                ?? throw new JsonException("The action JSON deserialized to null.");

            IReadOnlyList<ActionTrait> traits = ParseTraits(dto.Traits);
            IReadOnlyList<Neighbor> affects = ParseNeighbors(dto.Affects);

            return new ConscienceAction(
                dto.Id,
                new DescribedAgent(dto.Actor.Id, dto.Actor.Description),
                dto.Description,
                dto.Intent,
                traits,
                affects);
        }

        /// <summary>
        /// Writes a <see cref="ConscienceResult"/> to JSON.
        /// </summary>
        /// <param name="result">The result. Not null.</param>
        /// <returns>The result JSON.</returns>
        /// <exception cref="ArgumentNullException">The result is null.</exception>
        public static string WriteResult(ConscienceResult result)
        {
            ReasoningGuard.NotNull(result, nameof(result));

            ResultDto dto = new ResultDto
            {
                ActionId = result.ActionId,
                Verdict = result.verdict.ToString(),
                Source = result.source.ToString(),
                Upheld = ConvertFacets(result.Upheld),
                Violated = ConvertFacets(result.Violated),
                Sins = ConvertSins(result.Sins),
                Scripture = ConvertScripture(result.Scripture),
                Affected = ConvertAffected(result.Affected),
                Reason = result.Reason,
                LovingAlternative = result.LovingAlternative,
            };

            return JsonSerializer.Serialize(dto, Options);
        }

        private static List<AffectedDto> ConvertAffected(IReadOnlyList<Neighbor> affected)
        {
            List<AffectedDto> list = new List<AffectedDto>(affected.Count);
            for (int i = 0; i < affected.Count; i++)
            {
                list.Add(new AffectedDto
                {
                    AgentId = affected[i].Agent.Id,
                    Effect = affected[i].Effect,
                });
            }
            return list;
        }

        private static List<string> ConvertFacets(IReadOnlyList<CharterFacetId> facets)
        {
            List<string> names = new List<string>(facets.Count);
            for (int i = 0; i < facets.Count; i++)
            {
                names.Add(facets[i].ToString());
            }
            return names;
        }

        private static List<string> ConvertScripture(IReadOnlyList<ScriptureReference> scripture)
        {
            List<string> texts = new List<string>(scripture.Count);
            for (int i = 0; i < scripture.Count; i++)
            {
                texts.Add(scripture[i].ToString());
            }
            return texts;
        }

        private static List<string> ConvertSins(IReadOnlyList<SinId> sins)
        {
            List<string> names = new List<string>(sins.Count);
            for (int i = 0; i < sins.Count; i++)
            {
                names.Add(sins[i].ToString());
            }
            return names;
        }

        private static IReadOnlyList<Neighbor> ParseNeighbors(IReadOnlyList<NeighborDto> neighborDtos)
        {
            List<Neighbor> neighbors = new List<Neighbor>(neighborDtos.Count);
            for (int i = 0; i < neighborDtos.Count; i++)
            {
                NeighborDto n = neighborDtos[i];
                neighbors.Add(new Neighbor(
                    new DescribedAgent(n.AgentId, n.Description),
                    n.Effect,
                    n.IsDirect));
            }
            return neighbors.AsReadOnly();
        }

        private static IReadOnlyList<ActionTrait> ParseTraits(IReadOnlyList<string> traitNames)
        {
            List<ActionTrait> traits = new List<ActionTrait>(traitNames.Count);
            for (int i = 0; i < traitNames.Count; i++)
            {
                if (!Enum.TryParse<ActionTrait>(traitNames[i], false, out ActionTrait trait))
                {
                    throw new ArgumentException("No action trait has name '" + traitNames[i] + "'.", nameof(traitNames));
                }
                traits.Add(trait);
            }
            return traits.AsReadOnly();
        }

        internal sealed class ActionDto
        {
            public required ActorDto Actor { get; init; }
            public required List<NeighborDto> Affects { get; init; }
            public required string Description { get; init; }
            public required string Id { get; init; }
            public required string Intent { get; init; }
            public required List<string> Traits { get; init; }
        }

        internal sealed class ActorDto
        {
            public required string Description { get; init; }
            public required string Id { get; init; }
        }

        internal sealed class AffectedDto
        {
            public required string AgentId { get; init; }
            public required string Effect { get; init; }
        }

        internal sealed class NeighborDto
        {
            public required string AgentId { get; init; }
            public required string Description { get; init; }
            public required string Effect { get; init; }
            public required bool IsDirect { get; init; }
        }

        internal sealed class ResultDto
        {
            public required string ActionId { get; init; }
            public required List<AffectedDto> Affected { get; init; }
            public required string? LovingAlternative { get; init; }
            public required string Reason { get; init; }
            public required List<string> Scripture { get; init; }
            public required List<string> Sins { get; init; }
            public required string Source { get; init; }
            public required List<string> Upheld { get; init; }
            public required string Verdict { get; init; }
            public required List<string> Violated { get; init; }
        }
    }
}
