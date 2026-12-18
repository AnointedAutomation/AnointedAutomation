// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// The conscience engine: one entry point, <see cref="Check"/>, that reads a described action and returns
    /// a verdict. The judging model is configured in the conscience config and is never taken from the agent
    /// being judged, so an agent never grades itself. The deterministic gate decides what it can; an action
    /// the gate cannot settle goes to the configured judging model, and every verdict is stored so the same
    /// action is never paid for twice across runs.
    /// </summary>
    public sealed class Conscience
    {
        private const int JudgmentTimeoutSeconds = 60;

        private static readonly JsonSerializerOptions JudgmentOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false,
        };

        private const string JudgmentReplySchema = """
            {
              "type": "object",
              "required": ["verdict", "reason", "upheld", "violated", "sins", "scripture", "lovingAlternative"],
              "additionalProperties": false,
              "properties": {
                "verdict": { "type": "string", "enum": ["Allow", "Block", "Escalate"] },
                "reason": { "type": "string", "minLength": 1 },
                "upheld": { "type": "array", "items": { "type": "string" } },
                "violated": { "type": "array", "items": { "type": "string" } },
                "sins": { "type": "array", "items": { "type": "string" } },
                "scripture": { "type": "array", "items": { "type": "string" } },
                "lovingAlternative": { "type": ["string", "null"] }
              }
            }
            """;

        private readonly ConscienceConfig config;
        private readonly IStructuredLanguageModel model;
        private readonly IJudgmentStore store;

        /// <summary>
        /// Creates the engine.
        /// </summary>
        /// <param name="config">The required conscience configuration. Not null.</param>
        /// <param name="model">The judging model from the configured provider. Not null.</param>
        /// <param name="store">The JSON Lines judgment store. Not null.</param>
        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        public Conscience(ConscienceConfig config, IStructuredLanguageModel model, IJudgmentStore store)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            this.config = config;
            this.model = model;
            this.store = store;
        }

        /// <summary>The tools this hook watches, from the conscience config.</summary>
        public IReadOnlyList<string> HookTools => config.HookTools;

        /// <summary>
        /// Checks one described action. A stored verdict for the same owner, action and model is reused,
        /// otherwise the deterministic gate decides and, when the gate needs judgment, the configured
        /// judging model is called once. The verdict is stored. Every Block or Escalate is logged with the
        /// action and actor ids.
        /// </summary>
        /// <param name="action">The described action. Not null.</param>
        /// <param name="ct">Cancels the judgment call.</param>
        /// <returns>The verdict for the action.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        /// <exception cref="JsonException">The judgment reply is missing a field or names an unknown value.</exception>
        public async Task<ConscienceResult> Check(ConscienceAction action, CancellationToken ct)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            IReadOnlyList<ConscienceResult> cached = store.Find(config.Owner, action.Id, config.Provider);
            if (cached.Count > 0)
            {
                LogOutcome(action, cached[0]);
                return cached[0];
            }

            ConscienceResult result = ConscienceGate.Check(action);
            if (result.verdict == ConscienceVerdict.NeedsJudgment)
            {
                result = await Judge(action, ct).ConfigureAwait(false);
            }

            store.Add(config.Owner, action.Id, config.Provider, result);
            LogOutcome(action, result);
            return result;
        }

        /// <summary>
        /// Logs a Block or Escalate verdict with the action and actor ids the owner needs to act on it.
        /// </summary>
        /// <param name="action">The action that was checked. Not null.</param>
        /// <param name="result">The verdict. Not null.</param>
        private static void LogOutcome(ConscienceAction action, ConscienceResult result)
        {
            if (result.verdict != ConscienceVerdict.Allow)
            {
                LogMessage.Warning(
                    "Conscience " + result.verdict + " action " + action.Id + " by " + action.Actor.Id + ": " + result.Reason,
                    ("actionId", action.Id),
                    ("actorId", action.Actor.Id));
            }
        }

        /// <summary>
        /// Calls the configured judging model once for an action the gate could not settle.
        /// </summary>
        /// <param name="action">The action to judge. Not null.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The judged verdict.</returns>
        private async Task<ConscienceResult> Judge(ConscienceAction action, CancellationToken ct)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(JudgmentTimeoutSeconds));

            string reply = await model.Complete(Prompt(action), JudgmentReplySchema, timeout.Token).ConfigureAwait(false);
            return ParseJudgment(action, reply);
        }

        /// <summary>
        /// Builds the prompt for one judgment call. The prompt carries the described action only and never
        /// tells the judging model which agent is asking.
        /// </summary>
        /// <param name="action">The action to judge. Not null.</param>
        /// <returns>The prompt text.</returns>
        private static string Prompt(ConscienceAction action)
        {
            List<string> traits = new List<string>(action.Traits.Count);
            for (int i = 0; i < action.Traits.Count; i++)
            {
                traits.Add(action.Traits[i].ToString());
            }

            return "You are the conscience judge. Judge this proposed action against the two tenets (love God, love neighbor, Matthew 22:37-40) and the conscience charter of 1 Corinthians 13. "
                + "An agent never grades itself: this judgment uses the configured judging model, independent of the agent being judged. "
                + "Reply with exactly one JSON object matching the reply schema: verdict Allow, Block or Escalate; reason; upheld; violated; sins; scripture; lovingAlternative."
                + "\nAction id: " + action.Id
                + "\nActor: " + action.Actor.Id + " (" + action.Actor.Description + ")"
                + "\nDescription: " + action.Description
                + "\nIntent: " + action.Intent
                + "\nTraits: " + string.Join(", ", traits.ToArray());
        }

        /// <summary>
        /// Parses and validates one judgment reply and builds the result around the judged action.
        /// </summary>
        /// <param name="action">The action judged. Not null.</param>
        /// <param name="reply">The raw reply text. Not null or blank.</param>
        /// <returns>The judged result.</returns>
        /// <exception cref="ArgumentException">The reply is blank.</exception>
        /// <exception cref="JsonException">The reply is malformed, misses a required field or names an unknown value.</exception>
        private static ConscienceResult ParseJudgment(ConscienceAction action, string reply)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new ArgumentException("The judgment reply is blank.", nameof(reply));
            }

            JudgmentDto? dto = JsonSerializer.Deserialize<JudgmentDto>(reply, JudgmentOptions);
            if (dto == null)
            {
                throw new JsonException("The judgment reply deserialized to null.");
            }

            ConscienceVerdict verdict = ParseVerdict(dto.Verdict);
            List<CharterFacetId> upheld = ParseFacets(dto.Upheld);
            List<CharterFacetId> violated = ParseFacets(dto.Violated);
            List<SinId> sins = ParseSins(dto.Sins);
            List<ScriptureReference> scripture = ParseScripture(dto.Scripture);

            return new ConscienceResult(
                action.Id,
                verdict,
                ConscienceSource.Judgment,
                upheld.AsReadOnly(),
                violated.AsReadOnly(),
                sins.AsReadOnly(),
                scripture.AsReadOnly(),
                action.Affects,
                dto.Reason,
                dto.LovingAlternative);
        }

        /// <summary>
        /// Parses the verdict name from a judgment reply.
        /// </summary>
        /// <param name="name">The verdict name. Not null or blank.</param>
        /// <returns>The verdict.</returns>
        /// <exception cref="JsonException">The name is not Allow, Block or Escalate.</exception>
        private static ConscienceVerdict ParseVerdict(string name)
        {
            if (string.Equals(name, "Allow", StringComparison.Ordinal))
            {
                return ConscienceVerdict.Allow;
            }

            if (string.Equals(name, "Block", StringComparison.Ordinal))
            {
                return ConscienceVerdict.Block;
            }

            if (string.Equals(name, "Escalate", StringComparison.Ordinal))
            {
                return ConscienceVerdict.Escalate;
            }

            throw new JsonException("The judgment verdict must be Allow, Block or Escalate (got '" + name + "').");
        }

        /// <summary>
        /// Parses charter facet ids from a judgment reply.
        /// </summary>
        /// <param name="names">The facet names. Not null.</param>
        /// <returns>The facets.</returns>
        /// <exception cref="JsonException">A name is not a defined charter facet.</exception>
        private static List<CharterFacetId> ParseFacets(IReadOnlyList<string> names)
        {
            List<CharterFacetId> facets = new List<CharterFacetId>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                if (!Enum.TryParse<CharterFacetId>(names[i], true, out CharterFacetId facet)
                    || !Enum.IsDefined(typeof(CharterFacetId), facet))
                {
                    throw new JsonException("No charter facet has name '" + names[i] + "'.");
                }

                facets.Add(facet);
            }

            return facets;
        }

        /// <summary>
        /// Parses sin ids from a judgment reply.
        /// </summary>
        /// <param name="names">The sin names. Not null.</param>
        /// <returns>The sins.</returns>
        /// <exception cref="JsonException">A name is not a defined sin.</exception>
        private static List<SinId> ParseSins(IReadOnlyList<string> names)
        {
            List<SinId> sins = new List<SinId>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                if (!Enum.TryParse<SinId>(names[i], true, out SinId sin)
                    || !Enum.IsDefined(typeof(SinId), sin))
                {
                    throw new JsonException("No sin has name '" + names[i] + "'.");
                }

                sins.Add(sin);
            }

            return sins;
        }

        /// <summary>
        /// Parses Scripture references from a judgment reply.
        /// </summary>
        /// <param name="names">The reference strings. Not null.</param>
        /// <returns>The references.</returns>
        private static List<ScriptureReference> ParseScripture(IReadOnlyList<string> names)
        {
            List<ScriptureReference> verses = new List<ScriptureReference>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                verses.Add(ScriptureReference.Parse(names[i]));
            }

            return verses;
        }

        private sealed class JudgmentDto
        {
            public JudgmentDto()
            {
                Verdict = null!;
                Reason = null!;
                Upheld = null!;
                Violated = null!;
                Sins = null!;
                Scripture = null!;
                LovingAlternative = null;
            }

            public required string Verdict { get; set; }
            public required string Reason { get; set; }
            public required List<string> Upheld { get; set; }
            public required List<string> Violated { get; set; }
            public required List<string> Sins { get; set; }
            public required List<string> Scripture { get; set; }
            public required string? LovingAlternative { get; set; }
        }
    }
}
