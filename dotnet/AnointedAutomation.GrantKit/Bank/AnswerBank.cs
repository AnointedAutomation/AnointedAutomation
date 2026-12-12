// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// The bank of grant answers: every answer is an id, a title, topic tags and a numbered list of wordings. Adding a
    /// version keeps the earlier ones, a rollback moves the latest pointer back without deleting history, a retired
    /// answer leaves the tag search but stays in the bank, and the whole bank exports as schema-versioned JSON.
    /// Every change saves a new immutable <see cref="Answer"/>, and time comes only from <see cref="Clock"/>.
    /// </summary>
    public sealed class AnswerBank
    {
        /// <summary>The schema version of the JSON that <see cref="ToJson"/> writes.</summary>
        public const int SchemaVersion = 1;

        private readonly IAnswerBankStore _store;

        /// <summary>Creates a bank over a store and a clock.</summary>
        /// <param name="store">Where the answers are kept. Not null.</param>
        /// <param name="clock">The only source of time for a new version. Not null.</param>
        /// <exception cref="ArgumentNullException">The store or the clock is null.</exception>
        public AnswerBank(IAnswerBankStore store, IGrantClock clock)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            _store = store;
            Clock = clock;
        }

        /// <summary>The only source of time for a new version.</summary>
        public IGrantClock Clock { get; }

        /// <summary>Adds an answer at version 1.</summary>
        /// <param name="id">The caller's id for the question. Not blank, and not in the bank yet.</param>
        /// <param name="title">The question's title. Not blank.</param>
        /// <param name="tags">The topic tags, stored trimmed and lower-case.</param>
        /// <param name="text">The first wording. Not blank.</param>
        /// <param name="authorLabel">Who wrote the wording. Not blank.</param>
        /// <param name="usedForNote">Where it was used, in free text, or null when it was not used yet.</param>
        /// <returns>The new answer.</returns>
        /// <exception cref="ArgumentException">The id is already in the bank, or a field is blank.</exception>
        public Answer Add(
            string id,
            string title,
            IReadOnlyList<string> tags,
            string text,
            string authorLabel,
            string? usedForNote)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer needs an id.", nameof(id));
            }
            Answer? existing = _store.Find(id);
            if (existing != null)
            {
                throw new ArgumentException("The bank already holds an answer with id '" + id + "'.", nameof(id));
            }
            List<AnswerVersion> versions = new List<AnswerVersion>();
            versions.Add(new AnswerVersion(1, text, authorLabel, Clock.utcNow, usedForNote));
            Answer answer = new Answer(id, title, tags, 1, false, versions);
            _store.Save(answer);
            return answer;
        }

        /// <summary>Adds a wording as the next version of an answer and makes it the latest.</summary>
        /// <param name="id">The answer id. Must be in the bank and not retired.</param>
        /// <param name="text">The new wording. Not blank.</param>
        /// <param name="authorLabel">Who wrote the wording. Not blank.</param>
        /// <param name="usedForNote">Where it was used, in free text, or null when it was not used yet.</param>
        /// <returns>The new version, whose number is one more than the highest version of the answer.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id.</exception>
        /// <exception cref="InvalidOperationException">The answer is retired.</exception>
        /// <exception cref="ArgumentException">The text or the author label is blank.</exception>
        public AnswerVersion AddVersion(string id, string text, string authorLabel, string? usedForNote)
        {
            Answer answer = Require(id);
            if (answer.retired)
            {
                throw new InvalidOperationException("The answer '" + id + "' is retired, so it takes no new version.");
            }
            int next = answer.Versions[answer.Versions.Count - 1].version + 1;
            List<AnswerVersion> versions = new List<AnswerVersion>(answer.Versions);
            AnswerVersion version = new AnswerVersion(next, text, authorLabel, Clock.utcNow, usedForNote);
            versions.Add(version);
            _store.Save(new Answer(answer.Id, answer.Title, answer.Tags, next, answer.retired, versions));
            return version;
        }

        /// <summary>Gets a wording of an answer.</summary>
        /// <param name="id">The answer id.</param>
        /// <param name="version">The version number, or null for the latest version.</param>
        /// <returns>The version.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id, or it has no such version.</exception>
        public AnswerVersion Get(string id, int? version)
        {
            Answer answer = Require(id);
            if (version == null)
            {
                return answer.Versions[answer.latestVersion - 1];
            }
            int number = version.Value;
            if (number < 1 || number > answer.Versions.Count)
            {
                throw new KeyNotFoundException(
                    "The answer '" + id + "' has no version " + number.ToString(CultureInfo.InvariantCulture) + ".");
            }
            return answer.Versions[number - 1];
        }

        /// <summary>Gets the latest wording of an answer.</summary>
        /// <param name="id">The answer id.</param>
        /// <returns>The latest version.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id.</exception>
        public AnswerVersion Latest(string id)
        {
            return Get(id, null);
        }

        /// <summary>Makes an earlier version the latest one. Every version stays in the answer.</summary>
        /// <param name="id">The answer id.</param>
        /// <param name="version">The version to bring back; it must be earlier than the current latest.</param>
        /// <returns>The answer, with that version as its latest.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id.</exception>
        /// <exception cref="ArgumentException">The version does not exist or is not earlier than the latest.</exception>
        public Answer Rollback(string id, int version)
        {
            Answer answer = Require(id);
            if (version < 1 || version > answer.Versions.Count)
            {
                throw new ArgumentException(
                    "The answer '" + id + "' has no version " + version.ToString(CultureInfo.InvariantCulture) + ".",
                    nameof(version));
            }
            if (version >= answer.latestVersion)
            {
                throw new ArgumentException(
                    "A rollback goes to an earlier version; "
                    + version.ToString(CultureInfo.InvariantCulture)
                    + " is not earlier than the latest version "
                    + answer.latestVersion.ToString(CultureInfo.InvariantCulture)
                    + ".",
                    nameof(version));
            }
            Answer updated = answer.CopyWith(version, answer.retired, answer.Tags);
            _store.Save(updated);
            return updated;
        }

        /// <summary>Retires an answer: it leaves the tag search and the export keeps it.</summary>
        /// <param name="id">The answer id.</param>
        /// <returns>The retired answer.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id.</exception>
        public Answer Retire(string id)
        {
            Answer answer = Require(id);
            Answer updated = answer.CopyWith(answer.latestVersion, true, answer.Tags);
            _store.Save(updated);
            return updated;
        }

        /// <summary>Brings a retired answer back into the tag search.</summary>
        /// <param name="id">The answer id.</param>
        /// <returns>The answer, no longer retired.</returns>
        /// <exception cref="KeyNotFoundException">No answer has that id.</exception>
        public Answer Unretire(string id)
        {
            Answer answer = Require(id);
            Answer updated = answer.CopyWith(answer.latestVersion, false, answer.Tags);
            _store.Save(updated);
            return updated;
        }

        /// <summary>Finds the answers that carry the given topic tags, in id order.</summary>
        /// <param name="tags">One tag or more. Each is trimmed and lower-cased before it is compared.</param>
        /// <param name="match">All for answers with every tag, Any for answers with at least one.</param>
        /// <returns>The answers, retired ones excluded, ordered by id with the ordinal rule.</returns>
        /// <exception cref="ArgumentException">The tag list is empty, a tag is blank, or the match is None.</exception>
        /// <exception cref="ArgumentNullException">The tag list is null.</exception>
        public IReadOnlyList<Answer> FindByTags(IReadOnlyList<string> tags, TagMatch match)
        {
            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }
            if (tags.Count == 0)
            {
                throw new ArgumentException("A tag search needs at least one tag.", nameof(tags));
            }
            if (match == TagMatch.None)
            {
                throw new ArgumentException("A tag search needs All or Any, not None.", nameof(match));
            }
            IReadOnlyList<string> wanted = BankRules.NormalizeTags(tags);
            List<Answer> found = new List<Answer>();
            List<Answer> answers = new List<Answer>(_store.All());
            answers.Sort(CompareById);
            for (int i = 0; i < answers.Count; i++)
            {
                Answer answer = answers[i];
                if (answer.retired)
                {
                    continue;
                }
                bool matches;
                if (match == TagMatch.All)
                {
                    matches = HasEveryTag(answer, wanted);
                }
                else
                {
                    matches = HasAnyTag(answer, wanted);
                }
                if (matches)
                {
                    found.Add(answer);
                }
            }
            return found;
        }

        /// <summary>Renames a topic tag on every answer that has it.</summary>
        /// <param name="from">The tag to replace. Not blank.</param>
        /// <param name="to">The tag to store instead. Not blank, and not the same as <paramref name="from"/>.</param>
        /// <returns>The number of answers changed.</returns>
        /// <exception cref="ArgumentException">A tag is blank, or both tags are the same after normalization.</exception>
        public int RenameTag(string from, string to)
        {
            string source = BankRules.NormalizeTag(from);
            string target = BankRules.NormalizeTag(to);
            if (string.Equals(source, target, StringComparison.Ordinal))
            {
                throw new ArgumentException("A tag cannot be renamed to itself ('" + source + "').", nameof(to));
            }
            HashSet<string> changed = ReplaceTag(source, target);
            return changed.Count;
        }

        /// <summary>Merges several topic tags into one, on every answer that has them.</summary>
        /// <param name="from">The tags to absorb. One or more, none blank.</param>
        /// <param name="to">The tag to store instead. Not blank.</param>
        /// <returns>The number of answers changed, each counted once.</returns>
        /// <exception cref="ArgumentException">The tag list is empty or a tag is blank.</exception>
        /// <exception cref="ArgumentNullException">The tag list is null.</exception>
        public int MergeTags(IReadOnlyList<string> from, string to)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }
            if (from.Count == 0)
            {
                throw new ArgumentException("A merge needs at least one tag to absorb.", nameof(from));
            }
            string target = BankRules.NormalizeTag(to);
            HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < from.Count; i++)
            {
                string source = BankRules.NormalizeTag(from[i]);
                if (string.Equals(source, target, StringComparison.Ordinal))
                {
                    continue;
                }
                changed.UnionWith(ReplaceTag(source, target));
            }
            return changed.Count;
        }

        /// <summary>Writes the whole bank as schema-versioned JSON, in id order with the ordinal rule.</summary>
        /// <returns>The JSON text. The same bank always writes the same bytes.</returns>
        public string ToJson()
        {
            List<Answer> answers = new List<Answer>(_store.All());
            answers.Sort(CompareById);
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n  \"schemaVersion\": ");
            builder.Append(SchemaVersion.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n  \"answers\": ");
            if (answers.Count == 0)
            {
                builder.Append("[]\n}");
                return builder.ToString();
            }
            builder.Append("[\n");
            for (int i = 0; i < answers.Count; i++)
            {
                AppendAnswer(builder, answers[i]);
                if (i < answers.Count - 1)
                {
                    builder.Append(",\n");
                }
                else
                {
                    builder.Append("\n");
                }
            }
            builder.Append("  ]\n}");
            return builder.ToString();
        }

        private Answer Require(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer id is required.", nameof(id));
            }
            Answer? answer = _store.Find(id);
            if (answer == null)
            {
                throw new KeyNotFoundException("The bank has no answer '" + id + "'.");
            }
            return answer;
        }

        private HashSet<string> ReplaceTag(string source, string target)
        {
            HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
            List<Answer> answers = new List<Answer>(_store.All());
            answers.Sort(CompareById);
            for (int i = 0; i < answers.Count; i++)
            {
                Answer answer = answers[i];
                if (!HasTag(answer.Tags, source))
                {
                    continue;
                }
                List<string> tags = new List<string>();
                for (int t = 0; t < answer.Tags.Count; t++)
                {
                    string tag = answer.Tags[t];
                    if (string.Equals(tag, source, StringComparison.Ordinal))
                    {
                        tag = target;
                    }
                    tags.Add(tag);
                }
                Answer updated = new Answer(answer.Id, answer.Title, tags, answer.latestVersion, answer.retired, answer.Versions);
                _store.Save(updated);
                changed.Add(answer.Id);
            }
            return changed;
        }

        private static bool HasTag(IReadOnlyList<string> tags, string tag)
        {
            for (int i = 0; i < tags.Count; i++)
            {
                if (string.Equals(tags[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasEveryTag(Answer answer, IReadOnlyList<string> wanted)
        {
            for (int i = 0; i < wanted.Count; i++)
            {
                if (!HasTag(answer.Tags, wanted[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool HasAnyTag(Answer answer, IReadOnlyList<string> wanted)
        {
            for (int i = 0; i < wanted.Count; i++)
            {
                if (HasTag(answer.Tags, wanted[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static int CompareById(Answer left, Answer right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        private static void AppendAnswer(StringBuilder builder, Answer answer)
        {
            builder.Append("    {\n      \"id\": ");
            builder.Append(JsonSerializer.Serialize(answer.Id));
            builder.Append(",\n      \"title\": ");
            builder.Append(JsonSerializer.Serialize(answer.Title));
            builder.Append(",\n      \"tags\": ");
            if (answer.Tags.Count == 0)
            {
                builder.Append("[]");
            }
            else
            {
                builder.Append("[");
                for (int i = 0; i < answer.Tags.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(", ");
                    }
                    builder.Append(JsonSerializer.Serialize(answer.Tags[i]));
                }
                builder.Append("]");
            }
            builder.Append(",\n      \"latestVersion\": ");
            builder.Append(answer.latestVersion.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n      \"retired\": ");
            builder.Append(answer.retired ? "true" : "false");
            builder.Append(",\n      \"versions\": [\n");
            for (int i = 0; i < answer.Versions.Count; i++)
            {
                AppendVersion(builder, answer.Versions[i]);
                if (i < answer.Versions.Count - 1)
                {
                    builder.Append(",\n");
                }
                else
                {
                    builder.Append("\n");
                }
            }
            builder.Append("      ]\n    }");
        }

        private static void AppendVersion(StringBuilder builder, AnswerVersion version)
        {
            builder.Append("        {\n          \"version\": ");
            builder.Append(version.version.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n          \"text\": ");
            builder.Append(JsonSerializer.Serialize(version.Text));
            builder.Append(",\n          \"authorLabel\": ");
            builder.Append(JsonSerializer.Serialize(version.AuthorLabel));
            builder.Append(",\n          \"createdAt\": ");
            builder.Append(JsonSerializer.Serialize(version.createdDate.ToString("O", CultureInfo.InvariantCulture)));
            builder.Append(",\n          \"wordCount\": ");
            builder.Append(version.wordCount.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n          \"usedForNote\": ");
            if (version.UsedForNote == null)
            {
                builder.Append("null");
            }
            else
            {
                builder.Append(JsonSerializer.Serialize(version.UsedForNote));
            }
            builder.Append("\n        }");
        }
    }
}
