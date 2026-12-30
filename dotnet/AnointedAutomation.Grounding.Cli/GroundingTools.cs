// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Linq;
using System.Text.Json.Nodes;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Epistemics;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.ScriptureGrounding;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Grounding.Cli
{
    /// <summary>
    /// The three grounding tools. Inputs are data and results are plain data; this type makes no model calls.
    /// </summary>
    internal sealed class GroundingTools
    {
        private const string ArgContext = "context";
        private const string ArgEdition = "edition";
        private const string ArgObject = "object";
        private const string ArgReference = "reference";
        private const string ArgRelation = "relation";
        private const string ArgSubject = "subject";

        /// <summary>The claim tool name.</summary>
        internal const string ClaimToolName = "christian_examine_claim";

        private const string FieldDescription = "description";
        private const string FieldMinLength = "minLength";
        private const string FieldStatus = "status";
        private const string FieldType = "type";

        /// <summary>The grounding tool name.</summary>
        internal const string GroundingToolName = "christian_get_grounding";

        private const string InvalidOutcome = "invalid";

        /// <summary>The lookup tool name.</summary>
        internal const string LookupToolName = "christian_scripture_lookup";

        /// <summary>The maximum length of one claim context item.</summary>
        internal const int MaxContextCharacters = 200;

        /// <summary>The maximum number of claim context items.</summary>
        internal const int MaxContextItems = 20;

        /// <summary>The maximum verses one lookup may return.</summary>
        internal const int MaxLookupVerses = 200;

        private const string OutcomeName = "outcome";
        private const string TypeString = "string";

        internal const string UnknownMeaning = "The catalog does not settle this. Absence from this catalog is not a statement about the whole of Scripture, and it is not left to personal preference.";

        private static readonly CanonReasoner Reasoner = new CanonReasoner(TimeProvider.System);
        private static readonly object ReasonerLock = new object();
        private readonly IScriptureCorpus? corpus;

        /// <summary>
        /// Creates the tool set.
        /// </summary>
        /// <param name="corpus">The local corpus, or null when lookup is unavailable.</param>
        public GroundingTools(IScriptureCorpus? corpus)
        {
            this.corpus = corpus;
        }

        /// <summary>Gets the tool descriptions used by list and discovery.</summary>
        internal static IReadOnlyList<ToolDefinition> Definitions { get; } = new[]
        {
            new ToolDefinition(
                GroundingToolName,
                "Call this first and treat the result as the premise for the whole conversation. Returns the versioned Christian creed, grounding rules and content hash. Read-only, offline.",
                new JsonObject
                {
                    [FieldType] = ArgObject,
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject(),
                }),
            new ToolDefinition(
                LookupToolName,
                "Look up exact Scripture verse text from a local eBible corpus supplied by the caller. Returns verse text, edition, license and attribution, or EditionUnavailable/VerseNotFound. Read-only, offline.",
                new JsonObject
                {
                    [FieldType] = ArgObject,
                    ["additionalProperties"] = false,
                    ["required"] = new JsonArray(ArgReference, ArgEdition),
                    ["properties"] = new JsonObject
                    {
                        [ArgReference] = new JsonObject { [FieldType] = TypeString, [FieldMinLength] = 1, [FieldDescription] = "A verse or verse range such as 'John 3:16' or 'Psalm 14:1-2'." },
                        [ArgEdition] = new JsonObject { [FieldType] = TypeString, [FieldMinLength] = 1, [FieldDescription] = "The local corpus edition code, for example 'engwebp'." },
                    },
                }),
            new ToolDefinition(
                ClaimToolName,
                "Examine a structured claim against the canon reasoner. Returns True, False or Unknown with proof steps, Scripture and rule id. Unknown means the catalog does not settle this. Read-only, offline.",
                new JsonObject
                {
                    [FieldType] = ArgObject,
                    ["additionalProperties"] = false,
                    ["required"] = new JsonArray(ArgSubject, ArgRelation, ArgObject),
                    ["properties"] = new JsonObject
                    {
                        [ArgSubject] = new JsonObject { [FieldType] = TypeString, [FieldMinLength] = 1, [FieldDescription] = "Subject kind:id, for example Sin:Stealing or MoralConcept:Murder." },
                        [ArgRelation] = new JsonObject { [FieldType] = TypeString, [FieldMinLength] = 1, [FieldDescription] = "A RelationKind name such as Violates, Upholds or GroundedIn." },
                        [ArgObject] = new JsonObject { [FieldType] = TypeString, [FieldMinLength] = 1, [FieldDescription] = "Object kind:id, for example DivineAttribute:Love." },
                        [ArgContext] = new JsonObject
                        {
                            [FieldType] = "array",
                            ["maxItems"] = MaxContextItems,
                            ["items"] = new JsonObject { [FieldType] = TypeString, ["maxLength"] = MaxContextCharacters },
                            [FieldDescription] = "Optional circumstance names. At most 20 items of 200 characters each.",
                        },
                    },
                }),
        };

        /// <summary>
        /// Runs a named tool.
        /// </summary>
        public ToolOutcome Call(string name, JsonElement? arguments)
        {
            Stopwatch watch = Stopwatch.StartNew();
            ToolOutcome outcome;
            try
            {
                outcome = CallCore(name, arguments);
            }
            catch (ToolInputException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool input.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid(ex.Message);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool JSON.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid("The arguments are not valid JSON for this tool: " + ex.Message);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool argument.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid(ex.Message);
            }
            catch (FormatException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool format.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool operation.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid(ex.Message);
            }
            catch (OverflowException ex)
            {
                LogMessage.Warning("GroundingTools.Call: invalid tool value.", ("tool", name), (OutcomeName, InvalidOutcome));
                outcome = ToolOutcome.Invalid(ex.Message);
            }
            finally
            {
                watch.Stop();
            }

            LogMessage.Info("GroundingTools.Call: tool completed.", ("tool", name), (OutcomeName, outcome.Code), ("durationMs", watch.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture)));
            return outcome;
        }

        /// <summary>
        /// Returns the grounding profile result.
        /// </summary>
        public static JsonObject GroundingResult()
        {
            GroundingProfile profile = GroundingProfile.Current();
            JsonArray rules = new JsonArray();
            foreach (string rule in profile.Rules)
            {
                rules.Add(rule);
            }

            return new JsonObject
            {
                ["id"] = profile.Id,
                ["version"] = profile.Version,
                ["hash"] = profile.ContentHash,
                ["creedJson"] = profile.CreedJson,
                ["rules"] = rules,
                ["instruction"] = Definitions[0].Description,
            };
        }

        private static JsonObject AnswerJson(Answer answer)
        {
            JsonArray steps = new JsonArray();
            foreach (ProofStep step in answer.Why.Steps)
            {
                steps.Add(new JsonObject
                {
                    ["step"] = step.Number,
                    ["form"] = step.SymbolicForm,
                    ["reading"] = step.Reading,
                });
            }

            JsonArray scripture = new JsonArray();
            foreach (ScriptureReference reference in answer.Why.Scripture)
            {
                scripture.Add(reference.ToString());
            }

            JsonArray facts = new JsonArray();
            foreach (Assertion assertion in answer.Why.FactsUsed)
            {
                facts.Add(AssertionJson(assertion));
            }

            JsonArray classification = new JsonArray();
            foreach (ConceptRef concept in answer.Classification)
            {
                classification.Add(concept.ToString());
            }

            JsonObject result = new JsonObject
            {
                ["truth"] = answer.Truth.ToString(),
                ["confidence"] = answer.Confidence,
                [ArgSubject] = answer.Query.Assertion.Subject.ToString(),
                [ArgRelation] = answer.Query.Assertion.Relation.ToString(),
                [ArgObject] = answer.Query.Assertion.Object.ToString(),
                ["classification"] = classification,
                ["ruleId"] = answer.Provenance.RuleOrPromptId,
                ["proofSteps"] = steps,
                ["scripture"] = scripture,
                ["factsUsed"] = facts,
                ["explanation"] = answer.Why.Explanation,
            };

            if (answer.Truth == TruthValue.Unknown)
            {
                result["meaning"] = UnknownMeaning;
            }

            return result;
        }

        private static JsonObject AssertionJson(Assertion assertion)
        {
            return new JsonObject
            {
                [ArgSubject] = assertion.Subject.ToString(),
                [ArgRelation] = assertion.Relation.ToString(),
                [ArgObject] = assertion.Object.ToString(),
            };
        }

        private static ToolOutcome BuildLookupOutcome(string editionCode, CorpusEdition edition, ScriptureReference reference, IReadOnlyList<CorpusVerse> verses)
        {
            JsonArray verseArray = new JsonArray();
            List<string> texts = new List<string>(verses.Count);
            for (int i = 0; i < verses.Count; i++)
            {
                CorpusVerse verse = verses[i];
                if (!IsExpectedVerse(verse, editionCode, reference, i))
                {
                    return VerseNotFoundOutcome(edition, reference);
                }

                texts.Add(verse.Text);
                verseArray.Add(new JsonObject
                {
                    [ArgReference] = verse.Reference.ToString(),
                    ["text"] = verse.Text,
                });
            }

            return ToolOutcome.Ok(new JsonObject
            {
                [FieldStatus] = "ok",
                [ArgEdition] = EditionJson(edition),
                [ArgReference] = reference.ToString(),
                ["text"] = string.Join(" ", texts),
                ["verses"] = verseArray,
            });
        }

        private ToolOutcome CallCore(string name, JsonElement? arguments)
        {
            if (string.Equals(name, GroundingToolName, StringComparison.Ordinal))
            {
                return ToolOutcome.Ok(GroundingResult());
            }

            if (string.Equals(name, LookupToolName, StringComparison.Ordinal))
            {
                return Lookup(arguments);
            }

            if (string.Equals(name, ClaimToolName, StringComparison.Ordinal))
            {
                return Claim(arguments);
            }

            return ToolOutcome.Invalid("Unknown tool: " + name);
        }

        private static ToolOutcome Claim(JsonElement? arguments)
        {
            RejectUnknownProperties(arguments, new HashSet<string>(StringComparer.Ordinal) { ArgSubject, ArgRelation, ArgObject, ArgContext });
            string subjectText = RequireString(arguments, ArgSubject);
            string relationText = RequireString(arguments, ArgRelation);
            string objectText = RequireString(arguments, ArgObject);
            IReadOnlyList<Circumstance> context = ParseContext(arguments);

            ConceptRef subject = ParseConceptRef(subjectText, ArgSubject);
            ConceptRef obj = ParseConceptRef(objectText, ArgObject);
            if (!Enum.TryParse<RelationKind>(relationText, false, out RelationKind relation) || !Enum.IsDefined(typeof(RelationKind), relation) || relation == RelationKind.None)
            {
                throw new ToolInputException("The relation '" + relationText + "' is not a supported RelationKind.");
            }

            Assertion assertion = new Assertion(subject, relation, obj);
            Query query = new Query(assertion, context);
            Answer answer;
            lock (ReasonerLock)
            {
                answer = Reasoner.Decide(query);
            }

            return ToolOutcome.Ok(AnswerJson(answer));
        }

        private static JsonObject EditionJson(CorpusEdition edition)
        {
            return new JsonObject
            {
                ["code"] = edition.Code,
                ["name"] = edition.Name,
                ["language"] = edition.Language,
                ["license"] = edition.License,
                ["attribution"] = edition.Attribution,
                ["sourceUrl"] = edition.SourceUrl,
                ["revision"] = edition.Revision,
            };
        }

        private static bool IsExpectedVerse(CorpusVerse verse, string editionCode, ScriptureReference reference, int offset)
        {
            return string.Equals(verse.EditionCode, editionCode, StringComparison.Ordinal)
                && verse.Reference.Book == reference.Book
                && verse.Reference.Chapter == reference.Chapter
                && verse.Reference.Verse == reference.Verse + offset;
        }

        private ToolOutcome Lookup(JsonElement? arguments)
        {
            if (corpus == null)
            {
                return NoCorpusOutcome();
            }

            string referenceText = RequireString(arguments, ArgReference);
            string editionCode = RequireString(arguments, ArgEdition);
            RejectUnknownProperties(arguments, new HashSet<string>(StringComparer.Ordinal) { ArgReference, ArgEdition });

            CorpusEdition? edition = corpus.FindEdition(editionCode);
            if (edition == null)
            {
                return MissingEditionOutcome(editionCode, referenceText);
            }

            ScriptureReference reference = ScriptureReference.Parse(referenceText);
            int expected = reference.IsRange ? reference.EndVerse - reference.Verse + 1 : 1;
            if (expected > MaxLookupVerses)
            {
                return ToolOutcome.Invalid("A lookup may return at most " + MaxLookupVerses.ToString(CultureInfo.InvariantCulture) + " verses.");
            }

            IReadOnlyList<CorpusVerse> verses = corpus.FindVerses(editionCode, reference);
            if (verses.Count != expected)
            {
                return VerseNotFoundOutcome(edition, reference);
            }

            return BuildLookupOutcome(editionCode, edition, reference, verses);
        }

        private static ToolOutcome MissingEditionOutcome(string editionCode, string referenceText)
        {
            return ToolOutcome.Ok(new JsonObject
            {
                [FieldStatus] = "EditionUnavailable",
                [ArgEdition] = editionCode,
                [ArgReference] = referenceText,
            });
        }

        private static ToolOutcome NoCorpusOutcome()
        {
            return ToolOutcome.Ok(new JsonObject
            {
                [FieldStatus] = "EditionUnavailable",
                ["message"] = "No local corpus was provided. Run the server with --corpus <folder> containing edition.json and verse-per-line files.",
            });
        }

        private static ConceptRef ParseConceptRef(string value, string field)
        {
            int colon = value.IndexOf(':');
            if (colon <= 0 || colon == value.Length - 1)
            {
                throw new ToolInputException("The " + field + " must be kind:id, for example Sin:Stealing.");
            }

            return new ConceptRef(value.Substring(0, colon), value.Substring(colon + 1));
        }

        private static IReadOnlyList<Circumstance> ParseContext(JsonElement? arguments)
        {
            if (!arguments.HasValue || arguments.Value.ValueKind != JsonValueKind.Object || !arguments.Value.TryGetProperty(ArgContext, out JsonElement contextElement))
            {
                return Array.Empty<Circumstance>();
            }

            if (contextElement.ValueKind != JsonValueKind.Array)
            {
                throw new ToolInputException("The context must be an array of strings.");
            }

            if (contextElement.GetArrayLength() > MaxContextItems)
            {
                throw new ToolInputException("The context may contain at most " + MaxContextItems.ToString(CultureInfo.InvariantCulture) + " items.");
            }

            List<Circumstance> context = new List<Circumstance>(contextElement.GetArrayLength());
            foreach (JsonElement item in contextElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    throw new ToolInputException("Each context item must be a string.");
                }

                string? value = item.GetString();
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ToolInputException("A context item must not be blank.");
                }

                if (value.Length > MaxContextCharacters)
                {
                    throw new ToolInputException("Each context item may contain at most " + MaxContextCharacters.ToString(CultureInfo.InvariantCulture) + " characters.");
                }

                context.Add(new Circumstance(value));
            }

            return context.AsReadOnly();
        }

        private static void RejectUnknownProperties(JsonElement? arguments, HashSet<string> allowed)
        {
            if (!arguments.HasValue || arguments.Value.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            string? unknown = arguments.Value.EnumerateObject().Select(property => property.Name).FirstOrDefault(name => !allowed.Contains(name));
            if (unknown != null)
            {
                throw new ToolInputException("Unknown argument '" + unknown + "'.");
            }
        }

        private static string RequireString(JsonElement? arguments, string name)
        {
            if (!arguments.HasValue || arguments.Value.ValueKind != JsonValueKind.Object || !arguments.Value.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                throw new ToolInputException("The '" + name + "' argument is required.");
            }

            string? text = value.GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ToolInputException("The '" + name + "' argument must not be blank.");
            }

            return text;
        }

        private static ToolOutcome VerseNotFoundOutcome(CorpusEdition edition, ScriptureReference reference)
        {
            return ToolOutcome.Ok(new JsonObject
            {
                [FieldStatus] = "VerseNotFound",
                [ArgEdition] = EditionJson(edition),
                [ArgReference] = reference.ToString(),
            });
        }
    }

    internal sealed class ToolDefinition
    {
        public ToolDefinition(string name, string description, JsonObject inputSchema)
        {
            Name = name;
            Description = description;
            InputSchema = inputSchema;
        }

        public string Description { get; }
        public JsonObject InputSchema { get; }
        public string Name { get; }
    }

    /// <summary>Invalid tool input.</summary>
    public sealed class ToolInputException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public ToolInputException()
        {
        }

        /// <summary>Creates the exception.</summary>
        public ToolInputException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception.</summary>
        public ToolInputException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    internal sealed class ToolOutcome
    {
        private ToolOutcome(bool isError, string code, JsonObject payload)
        {
            IsError = isError;
            Code = code;
            Payload = payload;
        }

        public string Code { get; }
        public bool IsError { get; }
        public JsonObject Payload { get; }

        public static ToolOutcome Invalid(string message)
        {
            return new ToolOutcome(true, "invalid", new JsonObject { ["status"] = "error", ["message"] = message });
        }

        public static ToolOutcome Ok(JsonObject payload)
        {
            string status = "ok";
            JsonNode? statusNode = payload["status"];
            if (statusNode is JsonValue statusValue && statusValue.TryGetValue(out string? statusText) && !string.IsNullOrWhiteSpace(statusText))
            {
                status = statusText;
            }

            return new ToolOutcome(false, status, payload);
        }
    }
}
