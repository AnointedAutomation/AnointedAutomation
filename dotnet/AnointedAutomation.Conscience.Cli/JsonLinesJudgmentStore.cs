// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Text.Json;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// A JSON Lines judgment store: one judgment per line, found by streaming the file line by line so no
    /// whole-file load into memory is needed, and appends guarded by a <see cref="SemaphoreSlim"/>.
    /// </summary>
    public sealed class JsonLinesJudgmentStore : IJudgmentStore
    {
        private static readonly SemaphoreSlim AppendLock = new SemaphoreSlim(1, 1);
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };
        private readonly string path;

        /// <summary>
        /// Creates the store.
        /// </summary>
        /// <param name="path">The JSON Lines file path. Not null or blank.</param>
        /// <exception cref="ArgumentException">The path is null or blank.</exception>
        public JsonLinesJudgmentStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A judgment store path is required.", nameof(path));
            }

            this.path = path;
        }

        /// <summary>
        /// Appends one judgment line under a lock.
        /// </summary>
        /// <param name="owner">The owner who ordered the check. Not null.</param>
        /// <param name="actionKey">The stable key of the action. Not null.</param>
        /// <param name="model">The judging model that produced the verdict. Not null.</param>
        /// <param name="result">The verdict to store. Not null.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Add(string owner, string actionKey, string model, ConscienceResult result)
        {
            RequireNotNull(owner, nameof(owner));
            RequireNotNull(actionKey, nameof(actionKey));
            RequireNotNull(model, nameof(model));

            RequireNotNull(result, nameof(result));

            JudgmentLineDto lineDto = new JudgmentLineDto
            {
                Owner = owner,
                ActionKey = actionKey,
                Model = model,
                Result = ConscienceJson.WriteResult(result),
            };

            string line = JsonSerializer.Serialize(lineDto, Options);

            bool acquired = AppendLock.Wait(TimeSpan.FromSeconds(30));
            if (!acquired)
            {
                throw new TimeoutException("The judgment store append lock was not acquired within 30 seconds.");
            }
            try
            {
                string? directory = Path.GetDirectoryName(Path.GetFullPath(this.path));
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(this.path, line + Environment.NewLine);
            }
            finally
            {
                AppendLock.Release();
            }
        }

        /// <summary>
        /// Finds every stored judgment for the given owner, action key and model.
        /// </summary>
        /// <param name="owner">The owner who ordered the check. Not null.</param>
        /// <param name="actionKey">The stable key of the action. Not null.</param>
        /// <param name="model">The judging model that produced the verdict. Not null.</param>
        /// <returns>The stored judgments; empty when none match.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public IReadOnlyList<ConscienceResult> Find(string owner, string actionKey, string model)
        {
            RequireNotNull(owner, nameof(owner));
            RequireNotNull(actionKey, nameof(actionKey));
            RequireNotNull(model, nameof(model));

            List<ConscienceResult> found = new List<ConscienceResult>();
            if (!File.Exists(this.path))
            {
                return found;
            }

            using FileStream stream = new FileStream(this.path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader reader = new StreamReader(stream);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                JudgmentLineDto? lineDto = JsonSerializer.Deserialize<JudgmentLineDto>(line, Options);
                if (lineDto == null)
                {
                    continue;
                }

                if (!string.Equals(lineDto.Owner, owner, StringComparison.Ordinal)
                    || !string.Equals(lineDto.ActionKey, actionKey, StringComparison.Ordinal)
                    || !string.Equals(lineDto.Model, model, StringComparison.Ordinal))
                {
                    continue;
                }

                ConscienceResult? result = ReadResult(lineDto.Result);
                if (result != null)
                {
                    found.Add(result);
                }
            }

            return found;
        }

        private static List<Neighbor> ParseAffected(IReadOnlyList<AffectedReadDto> affected)
        {
            List<Neighbor> neighbors = new List<Neighbor>(affected.Count);
            for (int i = 0; i < affected.Count; i++)
            {
                AffectedReadDto a = affected[i];
                neighbors.Add(new Neighbor(new DescribedAgent(a.AgentId, a.Effect), a.Effect, false));
            }

            return neighbors;
        }

        private static List<CharterFacetId> ParseFacets(IReadOnlyList<string> names)
        {
            List<CharterFacetId> facets = new List<CharterFacetId>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                if (!Enum.TryParse<CharterFacetId>(names[i], true, out CharterFacetId facet))
                {
                    throw new JsonException("No charter facet has name '" + names[i] + "'.");
                }

                facets.Add(facet);
            }

            return facets;
        }

        private static List<ScriptureReference> ParseScripture(IReadOnlyList<string> names)
        {
            List<ScriptureReference> verses = new List<ScriptureReference>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                verses.Add(ScriptureReference.Parse(names[i]));
            }

            return verses;
        }

        private static List<SinId> ParseSins(IReadOnlyList<string> names)
        {
            List<SinId> sins = new List<SinId>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                if (!Enum.TryParse<SinId>(names[i], true, out SinId sin))
                {
                    throw new JsonException("No sin has name '" + names[i] + "'.");
                }

                sins.Add(sin);
            }

            return sins;
        }

        private static ConscienceSource ParseSource(string name)
        {
            if (!Enum.TryParse<ConscienceSource>(name, true, out ConscienceSource source))
            {
                throw new JsonException("No conscience source has name '" + name + "'.");
            }

            return source;
        }

        private static ConscienceVerdict ParseVerdict(string name)
        {
            if (!Enum.TryParse<ConscienceVerdict>(name, true, out ConscienceVerdict verdict))
            {
                throw new JsonException("No conscience verdict has name '" + name + "'.");
            }

            return verdict;
        }

        private static ConscienceResult? ReadResult(string resultJson)
        {
            ResultReadDto? dto = JsonSerializer.Deserialize<ResultReadDto>(resultJson, Options);
            if (dto == null)
            {
                return null;
            }

            ConscienceVerdict verdict = ParseVerdict(dto.Verdict);
            ConscienceSource source = ParseSource(dto.Source);
            IReadOnlyList<CharterFacetId> upheld = ParseFacets(dto.Upheld);
            IReadOnlyList<CharterFacetId> violated = ParseFacets(dto.Violated);
            IReadOnlyList<SinId> sins = ParseSins(dto.Sins);
            IReadOnlyList<ScriptureReference> scripture = ParseScripture(dto.Scripture);
            IReadOnlyList<Neighbor> affected = ParseAffected(dto.Affected);

            return new ConscienceResult(
                dto.ActionId,
                verdict,
                source,
                (upheld, violated),
                (sins, scripture),
                affected,
                (dto.Reason, dto.LovingAlternative));
        }

        private static void RequireNotNull(object? value, string name)
        {
            if (value == null)
            {
                throw new ArgumentNullException(name);
            }
        }

        internal sealed class AffectedReadDto
        {

            public required string AgentId { get; set; }
            public required string Effect { get; set; }
        }
        internal sealed class JudgmentLineDto
        {

            public required string ActionKey { get; set; }
            public required string Model { get; set; }
            public required string Owner { get; set; }
            public required string Result { get; set; }
        }

        internal sealed class ResultReadDto
        {

            public required string ActionId { get; set; }
            public required List<AffectedReadDto> Affected { get; set; }
            public required string? LovingAlternative { get; set; }
            public required string Reason { get; set; }
            public required List<string> Scripture { get; set; }
            public required List<string> Sins { get; set; }
            public required string Source { get; set; }
            public required List<string> Upheld { get; set; }
            public required string Verdict { get; set; }
            public required List<string> Violated { get; set; }
        }

    }
}
