// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AnointedAutomation.GrantKit.Trimming;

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

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        /// <summary>Creates a bank over a store and a clock.</summary>
        /// <param name="Store">Where the answers live. Not null.</param>
        /// <param name="Clock">The one time source. Not null.</param>
        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        public AnswerBank(IAnswerBankStore Store, IGrantClock Clock)
        {
            if (Store == null)
            {
                throw new ArgumentNullException(nameof(Store));
            }
            if (Clock == null)
            {
                throw new ArgumentNullException(nameof(Clock));
            }
            this.Store = Store;
            this.Clock = Clock;
        }

        /// <summary>Where the answers live.</summary>
        public IAnswerBankStore Store { get; }

        /// <summary>The one time source.</summary>
        public IGrantClock Clock { get; }

        /// <summary>
        /// Trims one answer's current version to a funder limit, keeping whole sentences and then whole clauses.
        /// </summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <param name="options">The limit and the word counting mode. Not null.</param>
        /// <returns>The trimmed text, the removed parts, the counts and, when the text cannot be cut, one finding.</returns>
        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        /// <exception cref="ArgumentException">The id is blank or the bank has no answer with that id.</exception>
        public TrimResult Latest(string id, TrimOptions options)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            Answer? answer = Store.Find(id);
            if (answer == null)
            {
                throw new ArgumentException("The bank has no answer with id '" + id + "'.", nameof(id));
            }
            return AnswerTrimmer.Trim(answer.Latest.Text, options);
        }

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
            Answer? existing = Store.Find(id);
            if (existing != null)
            {
                throw new ArgumentException("The bank already holds an answer with id '" + id + "'.", nameof(id));
            }
            List<AnswerVersion> versions = new List<AnswerVersion>();
            versions.Add(new AnswerVersion(1, text, authorLabel, Clock.utcNow, usedForNote));
            Answer answer = new Answer(id, title, tags, versions, 1, false);
            Store.Save(answer);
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
            Store.Save(new Answer(answer.Id, answer.Title, answer.Tags, versions, next, answer.retired));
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
            Store.Save(updated);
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
            Store.Save(updated);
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
            Store.Save(updated);
            return updated;
        }

        /// <summary>
        /// Finds every answer that carries the tags, retired answers excluded, ordered by id in ordinal order so the
        /// same bank always answers a lookup the same way.
        /// </summary>
        /// <param name="tags">The tags to look for, at least one. Each is matched case-insensitively.</param>
        /// <param name="match">Whether one tag or every tag must be present. <see cref="TagMatch.None"/> is rejected.</param>
        /// <returns>The matching answers, in id order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tags"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The list is empty, a tag is blank, or <paramref name="match"/> is None.
        /// </exception>
        public IReadOnlyList<Answer> FindByTags(IEnumerable<string> tags, TagMatch match)
        {
            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }
            if (match == TagMatch.None || (match != TagMatch.Any && match != TagMatch.All))
            {
                throw new ArgumentException(
                    "A tag lookup needs a match of Any or All, not " + match + ".", nameof(match));
            }

            List<string> wanted = new List<string>();
            foreach (string tag in tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    throw new ArgumentException("A tag to look for must not be blank.", nameof(tags));
                }
                wanted.Add(tag.Trim().ToLowerInvariant());
            }
            if (wanted.Count == 0)
            {
                throw new ArgumentException("A tag lookup needs at least one tag.", nameof(tags));
            }

            List<Answer> matches = new List<Answer>();
            IReadOnlyList<Answer> answers = Store.All();
            for (int i = 0; i < answers.Count; i++)
            {
                Answer answer = answers[i];
                if (answer.retired)
                {
                    continue;
                }
                if (Carries(answer, wanted, match))
                {
                    matches.Add(answer);
                }
            }

            matches.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return matches.AsReadOnly();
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

        /// <summary>
        /// Writes the whole bank as schema-versioned JSON, in id order with the ordinal rule and a fixed property
        /// order. The same bank always writes the same bytes.
        /// </summary>
        /// <returns>The JSON text, with LF line endings.</returns>
        public string ToJson()
        {
            List<Answer> answers = new List<Answer>(Store.All());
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

        private static bool Carries(Answer answer, IReadOnlyList<string> wanted, TagMatch match)
        {
            int found = 0;
            for (int i = 0; i < wanted.Count; i++)
            {
                if (HasTag(answer, wanted[i]))
                {
                    found++;
                }
            }

            if (match == TagMatch.All)
            {
                return found == wanted.Count;
            }

            return found > 0;
        }

        private static bool HasTag(Answer answer, string tag)
        {
            for (int i = 0; i < answer.Tags.Count; i++)
            {
                if (string.Equals(answer.Tags[i], tag, StringComparison.Ordinal))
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
            builder.Append(JsonSerializer.Serialize(answer.Id, JsonOptions));
            builder.Append(",\n      \"title\": ");
            builder.Append(JsonSerializer.Serialize(answer.Title, JsonOptions));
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
                    builder.Append(JsonSerializer.Serialize(answer.Tags[i], JsonOptions));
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
            builder.Append(JsonSerializer.Serialize(version.Text, JsonOptions));
            builder.Append(",\n          \"authorLabel\": ");
            builder.Append(JsonSerializer.Serialize(version.AuthorLabel, JsonOptions));
            builder.Append(",\n          \"createdAt\": ");
            builder.Append(JsonSerializer.Serialize(version.createdAt.ToString("O", CultureInfo.InvariantCulture), JsonOptions));
            builder.Append(",\n          \"wordCount\": ");
            builder.Append(version.wordCount.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n          \"usedForNote\": ");
            if (version.UsedForNote == null)
            {
                builder.Append("null");
            }
            else
            {
                builder.Append(JsonSerializer.Serialize(version.UsedForNote, JsonOptions));
            }
            builder.Append("\n        }");
        }

        private Answer Require(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer id is required.", nameof(id));
            }
            Answer? answer = Store.Find(id);
            if (answer == null)
            {
                throw new KeyNotFoundException("The bank has no answer '" + id + "'.");
            }
            return answer;
        }

        private HashSet<string> ReplaceTag(string source, string target)
        {
            HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
            List<Answer> answers = new List<Answer>(Store.All());
            answers.Sort(CompareById);
            for (int i = 0; i < answers.Count; i++)
            {
                Answer answer = answers[i];
                if (!HasTag(answer, source))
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
                Answer updated = answer.CopyWith(answer.latestVersion, answer.retired, tags);
                Store.Save(updated);
                changed.Add(answer.Id);
            }
            return changed;
        }
    }
}
